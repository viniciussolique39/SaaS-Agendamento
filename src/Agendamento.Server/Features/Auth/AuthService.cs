using AgendamentoLocal.Server.Auditoria;
using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Shared.Contratos.Auth;

namespace AgendamentoLocal.Server.Features.Auth;

public sealed class AuthService(AgendamentoDbContext db, RegistradorAuditoria auditoria, UsuarioAtual usuarioAtual)
{
    const string CredenciaisInvalidas = "Usuário ou senha inválidos.";

    public async Task<Resultado<Usuario>> EntrarAsync(Login dados)
    {
        var login = dados.Usuario.Trim().ToLowerInvariant();
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Login == login);

        if (usuario is not { Ativo: true } || !BCrypt.Net.BCrypt.Verify(dados.Senha, usuario.SenhaHash))
        {
            await auditoria.RegistrarAsync(AcaoAuditoria.FalhaLogin, nameof(Usuario), usuario?.Id, new { Login = login });
            return Erro.Validacao(CredenciaisInvalidas);
        }

        await auditoria.RegistrarAsync(AcaoAuditoria.Login, nameof(Usuario), usuario.Id, new { usuario.Login }, usuario);
        return usuario;
    }

    public Task RegistrarSaidaAsync() =>
        auditoria.RegistrarAsync(AcaoAuditoria.Logout, nameof(Usuario), usuarioAtual.Id);

    public async Task<Resultado<Usuario>> TrocarSenhaAsync(TrocarSenha dados)
    {
        var usuario = await db.Usuarios.FindAsync(usuarioAtual.Id);

        if (usuario is null)
            return Erro.NaoEncontrado("Usuário não encontrado.");

        if (!BCrypt.Net.BCrypt.Verify(dados.SenhaAtual, usuario.SenhaHash))
            return Erro.Validacao("A senha atual está incorreta.");

        if (dados.SenhaAtual == dados.NovaSenha)
            return Erro.Validacao("A nova senha precisa ser diferente da atual.");

        usuario.SenhaHash = BCrypt.Net.BCrypt.HashPassword(dados.NovaSenha);
        usuario.TrocarSenha = false;
        await db.SaveChangesAsync();

        return usuario;
    }

    public async Task<UsuarioLogado?> ObterLogadoAsync() =>
        await db.Usuarios.AsNoTracking()
            .Where(u => u.Id == usuarioAtual.Id)
            .Select(u => new UsuarioLogado(u.Id, u.Nome, u.Login, u.Perfil, u.ProfissionalId, u.TrocarSenha))
            .FirstOrDefaultAsync();
}
