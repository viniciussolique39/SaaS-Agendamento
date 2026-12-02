namespace AgendamentoLocal.Server.Features.Auth;

public sealed class IdentidadeMiddleware(RequestDelegate proximo)
{
    public Task InvokeAsync(HttpContext contexto)
    {
        IdentidadeRequisicao.Aplicar(contexto.RequestServices, contexto.User, contexto.Connection.RemoteIpAddress?.ToString());

        return proximo(contexto);
    }
}
