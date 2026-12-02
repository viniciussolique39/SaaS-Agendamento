using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Usuarios;

namespace AgendamentoLocal.Server.Features.Usuarios;

public static class UsuarioEndpoints
{
    public static void MapUsuarios(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/usuarios").WithTags("Usuários").RequireAuthorization(Politicas.Administrador);

        grupo.MapGet("/", (UsuarioService service) => service.ListarAsync());
        grupo.MapPost("/", Criar);
        grupo.MapPut("/{id:guid}", Atualizar);
        grupo.MapDelete("/{id:guid}", Excluir);
        grupo.MapPost("/{id:guid}/restaurar", async (Guid id, ExclusaoService service) =>
            (await service.RestaurarAsync<Usuario>(id)).ParaHttp(_ => Results.NoContent()));
    }

    static async Task<IResult> Criar(NovoUsuario dados, UsuarioService service) =>
        (await service.CriarAsync(dados)).Criado(u => $"/api/usuarios/{u.Id}");

    static async Task<IResult> Atualizar(Guid id, AtualizarUsuario dados, UsuarioService service) =>
        (await service.AtualizarAsync(id, dados)).ParaHttp();

    static async Task<IResult> Excluir(Guid id, UsuarioService service) =>
        (await service.ExcluirAsync(id)).ParaHttp(_ => Results.NoContent());
}
