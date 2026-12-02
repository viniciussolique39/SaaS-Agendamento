using System.Text.Json;
using AgendamentoLocal.Server.Dados;

namespace AgendamentoLocal.Server.Auditoria;

/// <summary>Eventos que não são alteração de dados (login, sincronização, backup) e por isso não passam pelo interceptor.</summary>
public sealed class RegistradorAuditoria(AgendamentoDbContext db, ContextoAuditoria contexto, TimeProvider relogio)
{
    public async Task RegistrarAsync(AcaoAuditoria acao, string entidade, Guid? registroId, object? detalhes = null, Usuario? usuario = null)
    {
        db.AuditLogs.Add(new AuditLog
        {
            DataHora = relogio.GetUtcNow().UtcDateTime,
            UsuarioId = usuario?.Id ?? contexto.UsuarioId,
            UsuarioNome = usuario?.Nome ?? contexto.UsuarioNome,
            DispositivoId = contexto.DispositivoId,
            Origem = contexto.Origem,
            Ip = contexto.Ip,
            Entidade = entidade,
            RegistroId = registroId?.ToString(),
            Acao = acao,
            Depois = detalhes is null ? null : JsonSerializer.Serialize(detalhes)
        });

        await db.SaveChangesAsync();
    }
}
