using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Bloqueios;

namespace AgendamentoLocal.Server.Features.Bloqueios;

public sealed class BloqueioService(AgendamentoDbContext db)
{
    public async Task<List<BloqueioDto>> ListarAsync(DateTime de, DateTime ate, Guid? profissionalId) =>
        await db.Bloqueios.AsNoTracking()
            .Where(b => b.Inicio < ate && de < b.Fim)
            .Where(b => profissionalId == null || b.ProfissionalId == null || b.ProfissionalId == profissionalId)
            .OrderBy(b => b.Inicio)
            .Select(b => ParaDto(b))
            .ToListAsync();

    public async Task<Resultado<BloqueioDto>> CriarAsync(SalvarBloqueio dados)
    {
        var id = dados.Id ?? Guid.CreateVersion7();

        if (await db.IdEmUsoAsync<Bloqueio>(id))
            return DbContextExtensions.IdRepetido();

        if (await ValidarAsync(dados) is { } erro)
            return erro;

        var bloqueio = Aplicar(new Bloqueio { Id = id, Motivo = "" }, dados);
        db.Bloqueios.Add(bloqueio);
        await db.SaveChangesAsync();

        return ParaDto(bloqueio);
    }

    public async Task<Resultado<BloqueioDto>> AtualizarAsync(Guid id, SalvarBloqueio dados)
    {
        var bloqueio = await db.Bloqueios.FindAsync(id);

        if (bloqueio is null)
            return Erro.NaoEncontrado("Bloqueio não encontrado.");

        if (await ValidarAsync(dados) is { } erro)
            return erro;

        Aplicar(bloqueio, dados);
        await db.SaveChangesAsync();

        return ParaDto(bloqueio);
    }

    async Task<Erro?> ValidarAsync(SalvarBloqueio dados)
    {
        if (dados.Fim <= dados.Inicio)
            return Erro.Validacao("O fim do bloqueio deve ser depois do início.");

        if (dados.ProfissionalId is { } id && !await db.Profissionais.AnyAsync(p => p.Id == id))
            return Erro.Validacao("Profissional não encontrado.");

        return null;
    }

    static Bloqueio Aplicar(Bloqueio b, SalvarBloqueio dados)
    {
        b.ProfissionalId = dados.ProfissionalId;
        b.Inicio = dados.Inicio;
        b.Fim = dados.Fim;
        b.Motivo = dados.Motivo.Trim();

        return b;
    }

    static BloqueioDto ParaDto(Bloqueio b) => new(b.Id, b.ProfissionalId, b.Inicio, b.Fim, b.Motivo);
}
