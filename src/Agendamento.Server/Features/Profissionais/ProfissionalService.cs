using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Profissionais;

namespace AgendamentoLocal.Server.Features.Profissionais;

public sealed class ProfissionalService(AgendamentoDbContext db)
{
    public async Task<List<ProfissionalDto>> ListarAsync(bool incluirInativos = false)
    {
        var profissionais = await db.Profissionais.AsNoTracking()
            .Where(p => incluirInativos || p.Ativo)
            .OrderBy(p => p.Nome)
            .ToListAsync();

        var servicos = await ServicosPorProfissionalAsync();

        return [.. profissionais.Select(p => ParaDto(p, servicos.GetValueOrDefault(p.Id, [])))];
    }

    public async Task<ProfissionalDto?> ObterAsync(Guid id)
    {
        var profissional = await db.Profissionais.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);

        return profissional is null ? null : ParaDto(profissional, await ServicoIdsAsync(id));
    }

    public async Task<Resultado<ProfissionalDto>> CriarAsync(SalvarProfissional dados)
    {
        var id = dados.Id ?? Guid.CreateVersion7();

        if (await db.IdEmUsoAsync<Profissional>(id))
            return DbContextExtensions.IdRepetido();

        if (await ValidarServicosAsync(dados.ServicoIds) is { } erro)
            return erro;

        var profissional = Aplicar(new Profissional { Id = id, Nome = "" }, dados);
        db.Profissionais.Add(profissional);
        await SincronizarServicosAsync(id, dados.ServicoIds);
        await db.SaveChangesAsync();

        return ParaDto(profissional, dados.ServicoIds);
    }

    public async Task<Resultado<ProfissionalDto>> AtualizarAsync(Guid id, SalvarProfissional dados)
    {
        var profissional = await db.Profissionais.FindAsync(id);

        if (profissional is null)
            return Erro.NaoEncontrado("Profissional não encontrado.");

        if (await ValidarServicosAsync(dados.ServicoIds) is { } erro)
            return erro;

        Aplicar(profissional, dados);
        await SincronizarServicosAsync(id, dados.ServicoIds);
        await db.SaveChangesAsync();

        return ParaDto(profissional, dados.ServicoIds);
    }

    async Task<Erro?> ValidarServicosAsync(List<Guid> servicoIds)
    {
        var encontrados = await db.Servicos.CountAsync(s => servicoIds.Contains(s.Id));

        return encontrados == servicoIds.Distinct().Count() ? null : Erro.Validacao("Um ou mais serviços não existem.");
    }

    async Task SincronizarServicosAsync(Guid profissionalId, List<Guid> servicoIds)
    {
        var atuais = await db.ProfissionaisServicos.Where(ps => ps.ProfissionalId == profissionalId).ToListAsync();

        db.ProfissionaisServicos.RemoveRange(atuais.Where(ps => !servicoIds.Contains(ps.ServicoId)));
        db.ProfissionaisServicos.AddRange(servicoIds.Distinct()
            .Where(servicoId => atuais.All(ps => ps.ServicoId != servicoId))
            .Select(servicoId => new ProfissionalServico { ProfissionalId = profissionalId, ServicoId = servicoId }));
    }

    async Task<Dictionary<Guid, List<Guid>>> ServicosPorProfissionalAsync() =>
        (await db.ProfissionaisServicos.AsNoTracking().ToListAsync())
            .GroupBy(ps => ps.ProfissionalId)
            .ToDictionary(g => g.Key, g => g.Select(ps => ps.ServicoId).ToList());

    Task<List<Guid>> ServicoIdsAsync(Guid profissionalId) =>
        db.ProfissionaisServicos.Where(ps => ps.ProfissionalId == profissionalId).Select(ps => ps.ServicoId).ToListAsync();

    static Profissional Aplicar(Profissional p, SalvarProfissional dados)
    {
        p.Nome = dados.Nome.Trim();
        p.Telefone = Telefone.Normalizar(dados.Telefone);
        p.Cor = dados.Cor.ToUpperInvariant();
        p.ComissaoPercentual = dados.ComissaoPercentual;
        p.Ativo = dados.Ativo;

        return p;
    }

    static ProfissionalDto ParaDto(Profissional p, List<Guid> servicoIds) =>
        new(p.Id, p.Nome, p.Telefone, p.Cor, p.ComissaoPercentual, p.Ativo, [.. servicoIds.Distinct()]);
}
