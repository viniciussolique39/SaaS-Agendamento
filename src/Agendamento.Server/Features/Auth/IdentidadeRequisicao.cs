using System.Security.Claims;
using AgendamentoLocal.Server.Auditoria;

namespace AgendamentoLocal.Server.Features.Auth;

public static class IdentidadeRequisicao
{
    public static void Aplicar(IServiceProvider servicos, ClaimsPrincipal principal, string? ip)
    {
        var usuario = servicos.GetRequiredService<UsuarioAtual>();
        usuario.Definir(principal);

        var auditoria = servicos.GetRequiredService<ContextoAuditoria>();
        auditoria.UsuarioId = usuario.Id;
        auditoria.UsuarioNome = usuario.Nome;
        auditoria.DispositivoId = usuario.DispositivoId;
        auditoria.Origem = usuario.DispositivoId is null ? OrigemAuditoria.Web : OrigemAuditoria.App;
        auditoria.Ip = ip;
    }
}
