using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Disponibilidade;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Mobile.Servicos;

/// <summary>Cria e altera agendamentos offline com as mesmas regras do servidor (CalculadoraDisponibilidade e RegrasAgendamento).</summary>
public sealed class AgendamentosLocais(FabricaBanco fabrica, CatalogoLocal catalogo, SessaoLocal sessao, TimeProvider relogio)
{
    public async Task<List<Intervalo>> HorariosLivresAsync(Guid profissionalId, IReadOnlyCollection<Guid> servicoIds, DateOnly data)
    {
        var fuso = await catalogo.FusoAsync();
        await using var banco = fabrica.Criar();
        var duracao = await banco.Servicos.Where(s => servicoIds.Contains(s.Id)).SumAsync(s => s.DuracaoMinutos);
        var dia = await DiaAgenda.CarregarAsync(banco, profissionalId, data, fuso, null);

        return CalculadoraDisponibilidade.HorariosLivres(data, TimeSpan.FromMinutes(duracao), dia.Expediente, [.. dia.Bloqueios, .. dia.Agendamentos], fuso, relogio.GetUtcNow().UtcDateTime);
    }

    public async Task<Resultado<Guid>> CriarAsync(NovoAgendamento dados)
    {
        if (Validacao.PrimeiroErro(dados) is { } mensagem)
            return Erro.Validacao(mensagem);

        await using var banco = fabrica.Criar();
        var servicos = await banco.Servicos.Where(s => dados.ServicoIds.Contains(s.Id)).ToListAsync();

        if (servicos.Count != dados.ServicoIds.Distinct().Count())
            return Erro.Validacao("Um ou mais serviços não existem.");

        var agendamento = Montar(dados, servicos);

        if (await ValidarHorarioAsync(banco, agendamento, dados.Encaixe) is { } erro)
            return erro;

        banco.Agendamentos.Add(agendamento);
        banco.AgendamentosServicos.AddRange(servicos.Select(s => new AgendamentoServico { AgendamentoId = agendamento.Id, ServicoId = s.Id, Preco = s.Preco, DuracaoMinutos = s.DuracaoMinutos }));
        await banco.SaveChangesAsync();

        return agendamento.Id;
    }

    public async Task<Resultado<Guid>> AlterarStatusAsync(Guid id, StatusAgendamento status, string? motivo = null)
    {
        await using var banco = fabrica.Criar();
        var agendamento = await banco.Agendamentos.FindAsync(id);

        if (agendamento is null)
            return Erro.NaoEncontrado("Agendamento não encontrado.");

        if (RegrasAgendamento.ValidarMudancaStatus(agendamento.Status, status, motivo) is { } mensagem)
            return Erro.Validacao(mensagem);

        agendamento.Status = status;
        agendamento.MotivoCancelamento = status == StatusAgendamento.Cancelado ? motivo!.Trim() : agendamento.MotivoCancelamento;
        await banco.SaveChangesAsync();

        return id;
    }

    public async Task<Resultado<Guid>> RemarcarAsync(Guid id, DateTime novoInicio, bool encaixe = false)
    {
        await using var banco = fabrica.Criar();
        var agendamento = await banco.Agendamentos.FindAsync(id);

        if (agendamento is null)
            return Erro.NaoEncontrado("Agendamento não encontrado.");

        if (!RegrasAgendamento.PodeRemarcar(agendamento.Status))
            return Erro.Validacao("Este agendamento não pode mais ser remarcado.");

        var duracao = agendamento.Fim - agendamento.Inicio;
        agendamento.Inicio = novoInicio;
        agendamento.Fim = novoInicio + duracao;
        agendamento.Encaixe = encaixe;

        if (await ValidarHorarioAsync(banco, agendamento, encaixe) is { } erro)
            return erro;

        agendamento.EmConflito = false;
        await banco.SaveChangesAsync();

        return id;
    }

    async Task<Erro?> ValidarHorarioAsync(BancoLocal banco, Agendamento agendamento, bool encaixe)
    {
        var fuso = await catalogo.FusoAsync();
        var pedido = new Intervalo(agendamento.Inicio, agendamento.Fim);
        var data = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(agendamento.Inicio, fuso));
        var dia = await DiaAgenda.CarregarAsync(banco, agendamento.ProfissionalId, data, fuso, agendamento.Id);

        if (dia.Agendamentos.Any(pedido.Sobrepoe))
            return Erro.Conflito("O profissional já tem um agendamento nesse horário.");

        if (dia.Bloqueios.Any(pedido.Sobrepoe))
            return Erro.Validacao("O horário está bloqueado (folga, feriado ou bloqueio).");

        return encaixe || CalculadoraDisponibilidade.CabeNoExpediente(pedido, dia.Expediente, [], fuso)
            ? null
            : Erro.Validacao("O horário está fora do expediente. Marque como encaixe para agendar mesmo assim.");
    }

    Agendamento Montar(NovoAgendamento dados, List<Servico> servicos) => new()
    {
        Id = dados.Id ?? Guid.CreateVersion7(),
        ClienteId = dados.ClienteId,
        ProfissionalId = sessao.VeSomenteAPropriaAgenda ? sessao.ProfissionalId!.Value : dados.ProfissionalId,
        Inicio = dados.Inicio,
        Fim = dados.Inicio.AddMinutes(servicos.Sum(s => s.DuracaoMinutos)),
        Status = StatusAgendamento.Agendado,
        ValorTotal = servicos.Sum(s => s.Preco),
        Encaixe = dados.Encaixe
    };
}
