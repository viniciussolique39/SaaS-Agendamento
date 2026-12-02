using System.Reflection;
using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Shared.Contratos.Sync;

namespace AgendamentoLocal.Server.Features.Sync;

public static class PingEndpoints
{
    public const string NomeServidor = "Agendamento";

    public static readonly string Versao =
        typeof(PingEndpoints).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    // Sem autenticação: o app e o instalador usam para saber se o servidor está no ar e qual é o ServerId.
    public static void MapPing(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/sync/ping", PingAsync).WithTags("Sincronização").AllowAnonymous();

    static async Task<PingResposta> PingAsync(AgendamentoDbContext db, TimeProvider relogio)
    {
        var negocio = await db.Negocios.AsNoTracking().Select(n => new { n.Nome, n.ServerId }).FirstAsync();

        return new PingResposta(NomeServidor, negocio.Nome, negocio.ServerId, Versao, relogio.GetUtcNow().UtcDateTime);
    }
}
