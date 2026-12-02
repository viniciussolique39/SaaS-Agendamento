using AgendamentoLocal.Server.Features.Auth;
using Microsoft.AspNetCore.Components.Authorization;

namespace AgendamentoLocal.Server.Portal;

/// <summary>
/// Ponte entre as telas do portal e os serviços. Cada operação roda num escopo novo (DbContext novo)
/// com a identidade de quem está logado, igual a uma requisição da API — então a auditoria sabe quem fez.
/// </summary>
public sealed class Operacoes(IServiceScopeFactory escopos, AuthenticationStateProvider autenticacao, IHttpContextAccessor http)
{
    // O IP só está disponível na conexão inicial do circuito; guardamos para a auditoria.
    readonly string? _ip = http.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public async Task<T> Executar<TServico, T>(Func<TServico, Task<T>> acao) where TServico : notnull
    {
        var estado = await autenticacao.GetAuthenticationStateAsync();
        await using var escopo = escopos.CreateAsyncScope();

        IdentidadeRequisicao.Aplicar(escopo.ServiceProvider, estado.User, _ip);

        return await acao(escopo.ServiceProvider.GetRequiredService<TServico>());
    }
}
