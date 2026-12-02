using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Contratos.ListaEspera;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Mobile.Servicos;

public sealed class ListaEsperaLocal(FabricaBanco fabrica, CatalogoLocal catalogo, AgendamentosLocais agendamentos)
{
    public async Task<List<ListaEsperaDto>> ListarAsync(DateOnly data)
    {
        await using var banco = fabrica.Criar();
        return await MontarAsync(banco, await banco.ListasEspera.AsNoTracking().Where(e => e.Data == data && e.Status == StatusListaEspera.Aguardando).ToListAsync());
    }

    public async Task<Resultado<Guid>> AdicionarAsync(NovaEspera dados)
    {
        if (dados.FaixaFim <= dados.FaixaInicio)
            return Erro.Validacao("O fim da faixa de horário deve ser depois do início.");

        await using var banco = fabrica.Criar();
        var espera = banco.ListasEspera.Add(new ListaEspera
        {
            ClienteId = dados.ClienteId,
            ServicoId = dados.ServicoId,
            ProfissionalId = dados.ProfissionalId,
            Data = dados.Data,
            FaixaInicio = dados.FaixaInicio,
            FaixaFim = dados.FaixaFim,
            Status = StatusListaEspera.Aguardando,
            Observacao = dados.Observacao
        }).Entity;
        await banco.SaveChangesAsync();

        return espera.Id;
    }

    /// <summary>Mesma regra do servidor (RegrasListaEspera): quem cabe no horário que acabou de ficar livre.</summary>
    public async Task<List<ListaEsperaDto>> SugestoesAsync(Guid profissionalId, DateTime inicioUtc, DateTime fimUtc)
    {
        var fuso = await catalogo.FusoAsync();
        var (inicio, fim) = (TimeZoneInfo.ConvertTimeFromUtc(inicioUtc, fuso), TimeZoneInfo.ConvertTimeFromUtc(fimUtc, fuso));
        var data = DateOnly.FromDateTime(inicio);

        await using var banco = fabrica.Criar();
        var faz = await banco.ProfissionaisServicos.Where(ps => ps.ProfissionalId == profissionalId).Select(ps => ps.ServicoId).ToListAsync();
        var duracoes = await banco.Servicos.ToDictionaryAsync(s => s.Id, s => s.DuracaoMinutos);
        var candidatos = (await banco.ListasEspera.AsNoTracking().Where(e => e.Data == data && faz.Contains(e.ServicoId)).ToListAsync())
            .Where(e => RegrasListaEspera.Combina(e, profissionalId, data, TimeOnly.FromDateTime(inicio), TimeOnly.FromDateTime(fim), duracoes.GetValueOrDefault(e.ServicoId)))
            .ToList();

        return await MontarAsync(banco, candidatos);
    }

    public async Task<Resultado<Guid>> EncaixarAsync(Guid esperaId, Guid profissionalId, DateTime inicioUtc)
    {
        await using var banco = fabrica.Criar();
        var espera = await banco.ListasEspera.FindAsync(esperaId);

        if (espera is not { Status: StatusListaEspera.Aguardando })
            return Erro.Validacao("Esta pessoa não está mais aguardando.");

        var agendamento = await agendamentos.CriarAsync(new NovoAgendamento(espera.ClienteId, profissionalId, inicioUtc, [espera.ServicoId]));

        if (!agendamento.Sucesso)
            return agendamento;

        espera.Status = StatusListaEspera.Encaixado;
        await banco.SaveChangesAsync();

        return agendamento;
    }

    public async Task CancelarAsync(Guid esperaId)
    {
        await using var banco = fabrica.Criar();

        if (await banco.ListasEspera.FindAsync(esperaId) is { } espera)
        {
            espera.Status = StatusListaEspera.Cancelado;
            await banco.SaveChangesAsync();
        }
    }

    static async Task<List<ListaEsperaDto>> MontarAsync(BancoLocal banco, List<ListaEspera> lista)
    {
        var clientes = await banco.Clientes.IgnoreQueryFilters().ToDictionaryAsync(c => c.Id);
        var servicos = await banco.Servicos.IgnoreQueryFilters().ToDictionaryAsync(s => s.Id);
        var profissionais = await banco.Profissionais.IgnoreQueryFilters().ToDictionaryAsync(p => p.Id, p => p.Nome);

        return [.. lista.OrderBy(e => e.FaixaInicio).Select(e => new ListaEsperaDto(
            e.Id, e.ClienteId, clientes.GetValueOrDefault(e.ClienteId)?.Nome ?? "Cliente", clientes.GetValueOrDefault(e.ClienteId)?.Telefone,
            e.ServicoId, servicos.GetValueOrDefault(e.ServicoId)?.Nome ?? "Serviço", servicos.GetValueOrDefault(e.ServicoId)?.DuracaoMinutos ?? 0,
            e.ProfissionalId, e.ProfissionalId is { } p ? profissionais.GetValueOrDefault(p) : null, e.Data, e.FaixaInicio, e.FaixaFim, e.Status, e.Observacao))];
    }
}
