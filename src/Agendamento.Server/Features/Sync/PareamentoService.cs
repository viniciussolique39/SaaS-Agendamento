using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Shared.Contratos.Sync;

namespace AgendamentoLocal.Server.Features.Sync;

public sealed class PareamentoService(AgendamentoDbContext db, CodigosPareamento codigos)
{
    public async Task<Resultado<ConvitePareamento>> GerarConviteAsync(Guid usuarioId, string url)
    {
        if (!await db.Usuarios.AnyAsync(u => u.Id == usuarioId && u.Ativo))
            return Erro.Validacao("Escolha um usuário ativo para o aparelho.");

        var serverId = await db.Negocios.Select(n => n.ServerId).FirstAsync();

        return new ConvitePareamento(url, codigos.Gerar(usuarioId).Codigo, serverId);
    }

    public async Task<Resultado<RespostaPareamento>> ParearAsync(PedidoPareamento pedido)
    {
        if (codigos.Consumir(pedido.Codigo) is not { } usuarioId)
            return Erro.Validacao("Código de pareamento inválido ou expirado. Gere um novo no portal.");

        var usuario = await db.Usuarios.FirstAsync(u => u.Id == usuarioId);
        var token = HashToken.Gerar();
        var dispositivo = await RegistrarAsync(pedido, usuario.Id, HashToken.Calcular(token));
        var negocio = await db.Negocios.FirstAsync();

        return new RespostaPareamento(dispositivo.Id, token, negocio.ServerId, negocio.Nome, usuario.Id, usuario.Nome, usuario.Perfil, usuario.ProfissionalId);
    }

    // Parear de novo o mesmo aparelho troca o token e o desbloqueia, em vez de criar outro registro.
    async Task<Dispositivo> RegistrarAsync(PedidoPareamento pedido, Guid usuarioId, string tokenHash)
    {
        var dispositivo = await db.Dispositivos.FirstOrDefaultAsync(d => d.DeviceId == pedido.DeviceId)
            ?? db.Dispositivos.Add(new Dispositivo { DeviceId = pedido.DeviceId, Nome = "", TokenHash = "" }).Entity;

        dispositivo.Nome = pedido.Nome.Trim();
        dispositivo.Modelo = pedido.Modelo?.Trim();
        dispositivo.UsuarioId = usuarioId;
        dispositivo.TokenHash = tokenHash;
        dispositivo.Bloqueado = false;
        await db.SaveChangesAsync();

        return dispositivo;
    }
}
