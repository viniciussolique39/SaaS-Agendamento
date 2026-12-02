using AgendamentoLocal.Server.Dados;

namespace AgendamentoLocal.Server.Features.Comum;

/// <summary>Exclusão (sempre lógica) e restauração, iguais para todo cadastro.</summary>
public sealed class ExclusaoService(AgendamentoDbContext db)
{
    public async Task<Resultado<Guid>> ExcluirAsync<T>(Guid id) where T : EntidadeRastreavel
    {
        var entidade = await db.Set<T>().FindAsync(id);

        if (entidade is null)
            return Erro.NaoEncontrado("Registro não encontrado.");

        db.Remove(entidade);
        await db.SaveChangesAsync();

        return id;
    }

    public async Task<Resultado<Guid>> RestaurarAsync<T>(Guid id) where T : EntidadeRastreavel
    {
        var entidade = await db.Set<T>().IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == id);

        if (entidade is null)
            return Erro.NaoEncontrado("Registro não encontrado.");

        if (entidade.DeletedAt is null)
            return Erro.Validacao("O registro não está excluído.");

        entidade.DeletedAt = null;
        entidade.DeletedBy = null;
        await db.SaveChangesAsync();

        return id;
    }
}
