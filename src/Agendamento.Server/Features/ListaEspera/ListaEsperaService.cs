using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Agendamentos;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Contratos.ListaEspera;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Server.Features.ListaEspera;

public sealed class ListaEsperaService(AgendamentoDbContext db, AgendamentoService agendamentos, FusoHorarioNegocio fusoNegocio)
{
    public Task<List<ListaEsperaDto>> ListarAsync(DateOnly? data, StatusListaEspera? status) =>
        MontarAsync(db.ListasEspera.Where(e => (data == null || e.Data == data) && (status == null || e.Status == status)));

    public async Task<Resultado<ListaEsperaDto>> CriarAsync(NovaEspera dados)
    {
        if (dados.FaixaFim <= dados.FaixaInicio)
            return Erro.Validacao("O fim da faixa de horário deve ser depois do início.");

        if (!await db.Clientes.AnyAsync(c => c.Id == dados.ClienteId) || !await db.Servicos.AnyAsync(s => s.Id == dados.ServicoId))
            return Erro.Validacao("Cliente ou serviço não encontrado.");

        var espera = db.ListasEspera.Add(new Shared.Entidades.ListaEspera
        {
            Id = dados.Id ?? Guid.CreateVersion7(),
            ClienteId = dados.ClienteId,
            ServicoId = dados.ServicoId,
            ProfissionalId = dados.ProfissionalId,
            Data = dados.Data,
            FaixaInicio = dados.FaixaInicio,
            FaixaFim = dados.FaixaFim,
            Status = StatusListaEspera.Aguardando,
            Observacao = dados.Observacao?.Trim()
        }).Entity;
        await db.SaveChangesAsync();

        return (await MontarAsync(db.ListasEspera.Where(e => e.Id == espera.Id)))[0];
    }

    /// <summary>Quem da lista combina com um horário que acabou de ficar livre (cancelamento ou remarcação).</summary>
    public async Task<List<ListaEsperaDto>> SugestoesAsync(Guid profissionalId, DateTime inicioUtc, DateTime fimUtc)
    {
        var fuso = await fusoNegocio.ObterAsync();
        var (inicio, fim) = (TimeZoneInfo.ConvertTimeFromUtc(inicioUtc, fuso), TimeZoneInfo.ConvertTimeFromUtc(fimUtc, fuso));
        var data = DateOnly.FromDateTime(inicio);
        var faz = await db.ProfissionaisServicos.Where(ps => ps.ProfissionalId == profissionalId).Select(ps => ps.ServicoId).ToListAsync();
        var candidatos = await MontarAsync(db.ListasEspera.Where(e => e.Data == data && e.Status == StatusListaEspera.Aguardando && faz.Contains(e.ServicoId)));

        return [.. candidatos.Where(c => RegrasListaEspera.Combina(
            new Shared.Entidades.ListaEspera { Data = c.Data, FaixaInicio = c.FaixaInicio, FaixaFim = c.FaixaFim, ProfissionalId = c.ProfissionalId, Status = c.Status },
            profissionalId, data, TimeOnly.FromDateTime(inicio), TimeOnly.FromDateTime(fim), c.DuracaoMinutos))];
    }

    public async Task<Resultado<AgendamentoDto>> EncaixarAsync(Guid id, Encaixar dados)
    {
        var espera = await db.ListasEspera.FindAsync(id);

        if (espera is not { Status: StatusListaEspera.Aguardando })
            return Erro.Validacao("Esta pessoa não está mais aguardando na lista.");

        var agendamento = await agendamentos.CriarAsync(new NovoAgendamento(espera.ClienteId, dados.ProfissionalId, dados.Inicio, [espera.ServicoId]));

        if (!agendamento.Sucesso)
            return agendamento;

        espera.Status = StatusListaEspera.Encaixado;
        await db.SaveChangesAsync();

        return agendamento;
    }

    public async Task<Resultado<Guid>> CancelarAsync(Guid id)
    {
        var espera = await db.ListasEspera.FindAsync(id);

        if (espera is null)
            return Erro.NaoEncontrado("Registro da lista de espera não encontrado.");

        espera.Status = StatusListaEspera.Cancelado;
        await db.SaveChangesAsync();

        return id;
    }

    async Task<List<ListaEsperaDto>> MontarAsync(IQueryable<Shared.Entidades.ListaEspera> filtro) =>
        await (
            from e in filtro.AsNoTracking()
            join c in db.Clientes.IgnoreQueryFilters() on e.ClienteId equals c.Id
            join s in db.Servicos.IgnoreQueryFilters() on e.ServicoId equals s.Id
            join p in db.Profissionais.IgnoreQueryFilters() on e.ProfissionalId equals p.Id into profissionais
            from p in profissionais.DefaultIfEmpty()
            orderby e.Data, e.FaixaInicio
            select new ListaEsperaDto(e.Id, e.ClienteId, c.Nome, c.Telefone, e.ServicoId, s.Nome, s.DuracaoMinutos, e.ProfissionalId, p == null ? null : p.Nome,
                e.Data, e.FaixaInicio, e.FaixaFim, e.Status, e.Observacao)).ToListAsync();
}
