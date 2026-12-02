using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Shared.Contratos.Usuarios;

namespace AgendamentoLocal.Server.Features.Usuarios;

public sealed class UsuarioService(AgendamentoDbContext db, UsuarioAtual usuarioAtual)
{
    public async Task<List<UsuarioDto>> ListarAsync() =>
        await db.Usuarios.AsNoTracking().OrderBy(u => u.Nome).Select(u => ParaDto(u)).ToListAsync();

    public async Task<Resultado<UsuarioDto>> CriarAsync(NovoUsuario dados)
    {
        var login = dados.Login.Trim().ToLowerInvariant();

        if (await db.Usuarios.AnyAsync(u => u.Login == login))
            return Erro.Conflito("Já existe um usuário com este login.");

        if (await ValidarProfissionalAsync(dados.Perfil, dados.ProfissionalId) is { } erro)
            return erro;

        var usuario = new Usuario
        {
            Nome = dados.Nome.Trim(),
            Login = login,
            SenhaHash = BCrypt.Net.BCrypt.HashPassword(dados.Senha),
            Perfil = dados.Perfil,
            ProfissionalId = dados.ProfissionalId,
            TrocarSenha = true
        };

        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();

        return ParaDto(usuario);
    }

    public async Task<Resultado<UsuarioDto>> AtualizarAsync(Guid id, AtualizarUsuario dados)
    {
        var usuario = await db.Usuarios.FindAsync(id);

        if (usuario is null)
            return Erro.NaoEncontrado("Usuário não encontrado.");

        if (await ValidarAtualizacaoAsync(usuario, dados) is { } erro)
            return erro;

        Aplicar(usuario, dados);
        await db.SaveChangesAsync();

        return ParaDto(usuario);
    }

    public async Task<Resultado<Guid>> ExcluirAsync(Guid id)
    {
        if (id == usuarioAtual.Id)
            return Erro.Validacao("Você não pode excluir o próprio usuário.");

        var usuario = await db.Usuarios.FindAsync(id);

        if (usuario is null)
            return Erro.NaoEncontrado("Usuário não encontrado.");

        if (usuario.Perfil == PerfilUsuario.Administrador && !await ExisteOutroAdministradorAsync(id))
            return Erro.Validacao("O sistema precisa ter pelo menos um administrador ativo.");

        db.Usuarios.Remove(usuario);
        await db.SaveChangesAsync();

        return id;
    }

    async Task<Erro?> ValidarAtualizacaoAsync(Usuario usuario, AtualizarUsuario dados)
    {
        var deixaDeSerAdmin = usuario.Perfil == PerfilUsuario.Administrador && (dados.Perfil != PerfilUsuario.Administrador || !dados.Ativo);

        if (deixaDeSerAdmin && !await ExisteOutroAdministradorAsync(usuario.Id))
            return Erro.Validacao("O sistema precisa ter pelo menos um administrador ativo.");

        return await ValidarProfissionalAsync(dados.Perfil, dados.ProfissionalId);
    }

    async Task<Erro?> ValidarProfissionalAsync(PerfilUsuario perfil, Guid? profissionalId)
    {
        if (perfil == PerfilUsuario.Profissional && profissionalId is null)
            return Erro.Validacao("Usuário com perfil Profissional precisa estar vinculado a um profissional.");

        if (profissionalId is { } id && !await db.Profissionais.AnyAsync(p => p.Id == id))
            return Erro.Validacao("Profissional não encontrado.");

        return null;
    }

    Task<bool> ExisteOutroAdministradorAsync(Guid id) =>
        db.Usuarios.AnyAsync(u => u.Id != id && u.Perfil == PerfilUsuario.Administrador && u.Ativo);

    static void Aplicar(Usuario usuario, AtualizarUsuario dados)
    {
        usuario.Nome = dados.Nome.Trim();
        usuario.Perfil = dados.Perfil;
        usuario.ProfissionalId = dados.ProfissionalId;
        usuario.Ativo = dados.Ativo;

        if (string.IsNullOrEmpty(dados.NovaSenha))
            return;

        usuario.SenhaHash = BCrypt.Net.BCrypt.HashPassword(dados.NovaSenha);
        usuario.TrocarSenha = true;
    }

    static UsuarioDto ParaDto(Usuario u) => new(u.Id, u.Nome, u.Login, u.Perfil, u.ProfissionalId, u.Ativo, u.TrocarSenha);
}
