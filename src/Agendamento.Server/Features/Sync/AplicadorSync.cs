using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using AgendamentoLocal.Server.Auditoria;
using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comandas;
using AgendamentoLocal.Shared.Contratos.Sync;
using AgendamentoLocal.Shared.Sincronizacao;

namespace AgendamentoLocal.Server.Features.Sync;

/// <summary>Aplica no banco do servidor uma alteração vinda do app: upsert pelo Id (reenvio não duplica) e mescla campo a campo.</summary>
public sealed class AplicadorSync(AgendamentoDbContext db, UsuarioAtual usuario, ContextoAuditoria auditoria, ReciboService recibos, TimeProvider relogio)
{
    static readonly MethodInfo _aplicarGenerico = typeof(AplicadorSync).GetMethod(nameof(AplicarAsync), BindingFlags.NonPublic | BindingFlags.Instance)!;
    static readonly ConcurrentDictionary<Type, MethodInfo> _porTipo = new();

    public async Task<ResultadoItemSync> AplicarAsync(AlteracaoSync alteracao)
    {
        if (EntidadesSync.Tipo(alteracao.Entidade) is not { } tipo)
            return Rejeitar(alteracao, "Tipo de registro desconhecido.");

        if (EntidadesSync.SoGestao.Contains(tipo) && usuario.Perfil == PerfilUsuario.Profissional)
            return Rejeitar(alteracao, "Seu perfil não pode alterar este cadastro.");

        if (Ler(alteracao, tipo) is not { } recebida || recebida.Id != alteracao.Id)
            return Rejeitar(alteracao, "Dados inválidos.");

        if (recebida is Agendamento a && usuario.VeSomenteAPropriaAgenda && a.ProfissionalId != usuario.ProfissionalId)
            return Rejeitar(alteracao, "Você só pode mexer na sua própria agenda.");

        var metodo = _porTipo.GetOrAdd(tipo, t => _aplicarGenerico.MakeGenericMethod(t));

        return await (Task<ResultadoItemSync>)metodo.Invoke(this, [alteracao, recebida])!;
    }

    async Task<ResultadoItemSync> AplicarAsync<T>(AlteracaoSync alteracao, T recebida) where T : EntidadeSincronizavel
    {
        var atual = await db.Set<T>().IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == recebida.Id);
        var horarioAnterior = atual is Agendamento anterior ? (anterior.ProfissionalId, anterior.Inicio) : default;
        var resultado = atual is null ? Inserir(recebida) : Mesclar(alteracao, atual, recebida);

        if (resultado.Status is StatusItemSync.Ignorado or StatusItemSync.Rejeitado)
            return resultado;

        if (!await SalvarAsync())
            return Rejeitar(alteracao, "O registro referencia outro que não existe no servidor.");

        // Comanda fechada no celular offline: o número do recibo é dado aqui, pelo servidor.
        if ((atual ?? recebida) is Comanda { Status: StatusComanda.Fechada } comanda)
            await recibos.EmitirSeFaltarAsync(comanda.Id);

        return (atual ?? recebida) is Agendamento agendamento && await RecalcularConflitosAsync(agendamento, horarioAnterior)
            ? resultado with { Status = StatusItemSync.Conflito, Mensagem = "Choque de horário com outro agendamento: os dois foram marcados para a recepção resolver." }
            : resultado;
    }

    async Task<bool> RecalcularConflitosAsync(Agendamento agendamento, (Guid ProfissionalId, DateTime Inicio) anterior)
    {
        if (anterior != default && anterior != (agendamento.ProfissionalId, agendamento.Inicio))
            await ConflitoHorario.RecalcularAsync(db, anterior.ProfissionalId, anterior.Inicio);

        return await ConflitoHorario.RecalcularAsync(db, agendamento.ProfissionalId, agendamento.Inicio, agendamento.Id);
    }

    ResultadoItemSync Inserir<T>(T recebida) where T : EntidadeSincronizavel
    {
        recebida.SyncVersion = 0;
        recebida.OriginDeviceId ??= usuario.DispositivoId;
        db.Set<T>().Add(recebida);

        return new ResultadoItemSync(typeof(T).Name, recebida.Id, StatusItemSync.Aplicado);
    }

    ResultadoItemSync Mesclar<T>(AlteracaoSync alteracao, T atual, T recebida) where T : EntidadeSincronizavel => (atual.DeletedAt, recebida.DeletedAt) switch
    {
        (not null, null) => Conflito(alteracao, atual, recebida, "O registro foi excluído no servidor; a alteração do app foi descartada."),
        (null, not null) => Excluir(alteracao, atual, recebida),
        (not null, not null) => new ResultadoItemSync(alteracao.Entidade, alteracao.Id, StatusItemSync.Ignorado),
        _ => MesclarCampos(alteracao, atual, recebida)
    };

    ResultadoItemSync Excluir<T>(AlteracaoSync alteracao, T atual, T recebida) where T : EntidadeSincronizavel
    {
        var excluidoEm = recebida.VersoesCampos.GetValueOrDefault(nameof(EntidadeRastreavel.DeletedAt), recebida.UpdatedAt);
        var editadoDepois = atual.UpdatedAt > excluidoEm;

        atual.DeletedAt = recebida.DeletedAt;
        atual.DeletedBy = recebida.DeletedBy;

        return editadoDepois
            ? Conflito(alteracao, atual, recebida, "Excluído no app depois de ter sido alterado no servidor: a exclusão foi mantida.")
            : new ResultadoItemSync(alteracao.Entidade, alteracao.Id, StatusItemSync.Aplicado);
    }

    ResultadoItemSync MesclarCampos<T>(AlteracaoSync alteracao, T atual, T recebida) where T : EntidadeSincronizavel
    {
        var (aplicou, perdedores) = MesclaCampos.Mesclar(atual, recebida);

        if (perdedores.Count > 0)
            return RegistrarPerdedores(alteracao, perdedores);

        return new ResultadoItemSync(alteracao.Entidade, alteracao.Id, aplicou ? StatusItemSync.Aplicado : StatusItemSync.Ignorado);
    }

    ResultadoItemSync RegistrarPerdedores(AlteracaoSync alteracao, List<MesclaCampos.Perdedor> perdedores)
    {
        RegistrarConflito(alteracao,
            perdedores.ToDictionary(p => p.Campo, p => p.ValorMantido),
            perdedores.ToDictionary(p => p.Campo, p => p.ValorDoApp));

        return new ResultadoItemSync(alteracao.Entidade, alteracao.Id, StatusItemSync.Conflito,
            $"Alteração mais recente no servidor manteve: {string.Join(", ", perdedores.Select(p => p.Campo))}.");
    }

    ResultadoItemSync Conflito<T>(AlteracaoSync alteracao, T atual, T recebida, string mensagem) where T : EntidadeSincronizavel
    {
        RegistrarConflito(alteracao, atual, recebida);
        return new ResultadoItemSync(alteracao.Entidade, alteracao.Id, StatusItemSync.Conflito, mensagem);
    }

    // A versão perdedora fica no AuditLog: "Antes" é o que ficou no servidor, "Depois" é o que o app mandou.
    void RegistrarConflito(AlteracaoSync alteracao, object mantido, object descartado) => db.AuditLogs.Add(new AuditLog
    {
        DataHora = relogio.GetUtcNow().UtcDateTime,
        UsuarioId = auditoria.UsuarioId,
        UsuarioNome = auditoria.UsuarioNome,
        DispositivoId = auditoria.DispositivoId,
        Origem = OrigemAuditoria.Sincronizacao,
        Ip = auditoria.Ip,
        Entidade = alteracao.Entidade,
        RegistroId = alteracao.Id.ToString(),
        Acao = AcaoAuditoria.Conflito,
        Antes = JsonSerializer.Serialize(mantido, JsonSync.Opcoes),
        Depois = JsonSerializer.Serialize(descartado, JsonSync.Opcoes)
    });

    async Task<bool> SalvarAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    static EntidadeSincronizavel? Ler(AlteracaoSync alteracao, Type tipo)
    {
        try
        {
            return alteracao.Dados.Deserialize(tipo, JsonSync.Opcoes) as EntidadeSincronizavel;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    static ResultadoItemSync Rejeitar(AlteracaoSync alteracao, string mensagem) =>
        new(alteracao.Entidade, alteracao.Id, StatusItemSync.Rejeitado, mensagem);
}
