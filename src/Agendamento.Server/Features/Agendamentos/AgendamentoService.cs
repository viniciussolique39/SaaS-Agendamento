using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Server.Features.Sync;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Disponibilidade;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Server.Features.Agendamentos;

public sealed class AgendamentoService(
    AgendamentoDbContext db, AgendaProfissional agenda, AgendamentoConsulta consulta, UsuarioAtual usuario)
{
    public Task<List<AgendamentoDto>> ListarAsync(DateTime de, DateTime ate, Guid? profissionalId)
    {
        // O profissional só enxerga a própria agenda, seja qual for o filtro pedido.
        var filtroProfissional = usuario.VeSomenteAPropriaAgenda ? usuario.ProfissionalId : profissionalId;

        return consulta.MontarAsync(db.Agendamentos.Where(a =>
            a.Inicio < ate && de < a.Fim && (filtroProfissional == null || a.ProfissionalId == filtroProfissional)));
    }

    public async Task<Resultado<AgendamentoDto>> ObterAsync(Guid id) =>
        await consulta.ObterAsync(id) is { } dto
            ? PodeAcessar(dto.ProfissionalId) ? dto : SemAcesso()
            : NaoEncontrado();

    public Task<Resultado<AgendamentoDto>> CriarAsync(NovoAgendamento dados) =>
        db.EmTransacaoAsync(async () =>
        {
            var validacao = await ValidarNovoAsync(dados);

            if (!validacao.Sucesso)
                return validacao.Erro;

            var agendamento = Montar(dados, validacao.Valor);

            if (await agenda.ValidarHorarioAsync(dados.ProfissionalId, new(agendamento.Inicio, agendamento.Fim), dados.Encaixe) is { } erro)
                return erro;

            db.Agendamentos.Add(agendamento);
            db.AgendamentosServicos.AddRange(validacao.Valor.Select(s => new AgendamentoServico
            {
                AgendamentoId = agendamento.Id,
                ServicoId = s.Id,
                Preco = s.Preco,
                DuracaoMinutos = s.DuracaoMinutos
            }));
            await db.SaveChangesAsync();

            return await RecarregarAsync(agendamento.Id);
        });

    public async Task<Resultado<AgendamentoDto>> AlterarStatusAsync(Guid id, AlterarStatus dados)
    {
        var agendamento = await db.Agendamentos.FindAsync(id);

        if (agendamento is null)
            return NaoEncontrado();

        if (!PodeAcessar(agendamento.ProfissionalId))
            return SemAcesso();

        if (RegrasAgendamento.ValidarMudancaStatus(agendamento.Status, dados.Status, dados.Motivo) is { } mensagem)
            return Erro.Validacao(mensagem);

        agendamento.Status = dados.Status;
        agendamento.MotivoCancelamento = dados.Status == StatusAgendamento.Cancelado ? dados.Motivo!.Trim() : agendamento.MotivoCancelamento;
        await db.SaveChangesAsync();
        await ConflitoHorario.RecalcularAsync(db, agendamento.ProfissionalId, agendamento.Inicio);

        return await RecarregarAsync(id);
    }

    public Task<Resultado<AgendamentoDto>> RemarcarAsync(Guid id, Remarcar dados) =>
        db.EmTransacaoAsync(async () =>
        {
            var agendamento = await db.Agendamentos.FindAsync(id);

            if (agendamento is null)
                return NaoEncontrado();

            if (await ValidarRemarcacaoAsync(agendamento, dados) is { } erro)
                return erro;

            var (profissionalAnterior, inicioAnterior) = (agendamento.ProfissionalId, agendamento.Inicio);
            var duracao = agendamento.Fim - agendamento.Inicio;
            agendamento.ProfissionalId = dados.ProfissionalId ?? agendamento.ProfissionalId;
            agendamento.Inicio = dados.NovoInicio;
            agendamento.Fim = dados.NovoInicio + duracao;
            agendamento.Encaixe = dados.Encaixe;
            agendamento.EmConflito = false;
            await db.SaveChangesAsync();
            await ConflitoHorario.RecalcularAsync(db, profissionalAnterior, inicioAnterior);

            return await RecarregarAsync(id);
        });

    async Task<Erro?> ValidarRemarcacaoAsync(Agendamento agendamento, Remarcar dados)
    {
        if (!PodeAcessar(agendamento.ProfissionalId))
            return SemAcesso();

        if (!RegrasAgendamento.PodeRemarcar(agendamento.Status))
            return Erro.Validacao($"Um agendamento {RegrasAgendamento.Descrever(agendamento.Status).ToLowerInvariant()} não pode ser remarcado.");

        var profissionalId = dados.ProfissionalId ?? agendamento.ProfissionalId;
        var pedido = new Intervalo(dados.NovoInicio, dados.NovoInicio + (agendamento.Fim - agendamento.Inicio));

        if (profissionalId != agendamento.ProfissionalId && await ValidarProfissionalAsync(profissionalId, await ServicoIdsAsync(agendamento.Id)) is { } erro)
            return erro;

        return await agenda.ValidarHorarioAsync(profissionalId, pedido, dados.Encaixe, agendamento.Id);
    }

    async Task<Resultado<List<Servico>>> ValidarNovoAsync(NovoAgendamento dados)
    {
        if (dados.Id is { } id && await db.IdEmUsoAsync<Agendamento>(id))
            return DbContextExtensions.IdRepetido();

        if (!PodeAcessar(dados.ProfissionalId))
            return SemAcesso();

        if (!await db.Clientes.AnyAsync(c => c.Id == dados.ClienteId))
            return Erro.Validacao("Cliente não encontrado.");

        if (await ValidarProfissionalAsync(dados.ProfissionalId, dados.ServicoIds) is { } erro)
            return erro;

        return await db.Servicos.Where(s => dados.ServicoIds.Contains(s.Id)).ToListAsync();
    }

    async Task<Erro?> ValidarProfissionalAsync(Guid profissionalId, List<Guid> servicoIds)
    {
        if (!await db.Profissionais.AnyAsync(p => p.Id == profissionalId && p.Ativo))
            return Erro.Validacao("Profissional não encontrado ou inativo.");

        var servicos = servicoIds.Distinct().ToList();
        var ativos = await db.Servicos.CountAsync(s => servicos.Contains(s.Id) && s.Ativo);

        if (ativos != servicos.Count)
            return Erro.Validacao("Um ou mais serviços não existem ou estão inativos.");

        var realiza = await db.ProfissionaisServicos.CountAsync(ps => ps.ProfissionalId == profissionalId && servicos.Contains(ps.ServicoId));

        return realiza == servicos.Count ? null : Erro.Validacao("O profissional não realiza todos os serviços escolhidos.");
    }

    Task<List<Guid>> ServicoIdsAsync(Guid agendamentoId) =>
        db.AgendamentosServicos.Where(s => s.AgendamentoId == agendamentoId).Select(s => s.ServicoId).ToListAsync();

    static Agendamento Montar(NovoAgendamento dados, List<Servico> servicos) => new()
    {
        Id = dados.Id ?? Guid.CreateVersion7(),
        ClienteId = dados.ClienteId,
        ProfissionalId = dados.ProfissionalId,
        Inicio = dados.Inicio,
        Fim = dados.Inicio.AddMinutes(servicos.Sum(s => s.DuracaoMinutos)),
        Status = StatusAgendamento.Agendado,
        ValorTotal = servicos.Sum(s => s.Preco),
        Encaixe = dados.Encaixe
    };

    async Task<Resultado<AgendamentoDto>> RecarregarAsync(Guid id) => (await consulta.ObterAsync(id))!;

    bool PodeAcessar(Guid profissionalId) => !usuario.VeSomenteAPropriaAgenda || usuario.ProfissionalId == profissionalId;

    static Erro NaoEncontrado() => Erro.NaoEncontrado("Agendamento não encontrado.");

    static Erro SemAcesso() => Erro.Proibido("Você só pode mexer na sua própria agenda.");
}
