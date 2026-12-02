using AgendamentoLocal.Server.Dados;

namespace AgendamentoLocal.Server.Features.Sync;

public sealed class DispositivoService(AgendamentoDbContext db)
{
    public Task<List<DispositivoDto>> ListarAsync() =>
        (from d in db.Dispositivos.AsNoTracking()
         join u in db.Usuarios.IgnoreQueryFilters() on d.UsuarioId equals u.Id
         orderby d.Nome
         select new DispositivoDto(d.Id, d.Nome, d.Modelo, u.Nome, d.UltimaSincronizacao, d.Bloqueado)).ToListAsync();

    public async Task<Resultado<Guid>> DefinirBloqueioAsync(Guid id, bool bloqueado)
    {
        var dispositivo = await db.Dispositivos.FindAsync(id);

        if (dispositivo is null)
            return Erro.NaoEncontrado("Dispositivo não encontrado.");

        dispositivo.Bloqueado = bloqueado;
        await db.SaveChangesAsync();

        return id;
    }
}
