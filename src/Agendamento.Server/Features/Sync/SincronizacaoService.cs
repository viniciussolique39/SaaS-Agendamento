using System.Reflection;
using System.Text.Json;
using AgendamentoLocal.Server.Auditoria;
using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Negocios;
using AgendamentoLocal.Shared.Contratos.Sync;
using AgendamentoLocal.Shared.Sincronizacao;

namespace AgendamentoLocal.Server.Features.Sync;

public sealed class SincronizacaoService(
    AgendamentoDbContext db, AplicadorSync aplicador, NegocioService negocio, UsuarioAtual usuario, ContextoAuditoria auditoria,
    RegistradorAuditoria registrador, TimeProvider relogio)
{
    public const int LimitePadrao = 500;

    static readonly MethodInfo _lerGenerico = typeof(SincronizacaoService).GetMethod(nameof(LerAsync), BindingFlags.NonPublic | BindingFlags.Instance)!;

    public async Task<RespostaPush> ReceberAsync(PedidoPush pedido)
    {
        auditoria.Origem = OrigemAuditoria.Sincronizacao;
        var inicio = relogio.GetUtcNow().UtcDateTime;
        var itens = new List<ResultadoItemSync>();

        foreach (var alteracao in pedido.Alteracoes.OrderBy(a => EntidadesSync.Ordem(a.Entidade)))
            itens.Add(await aplicador.AplicarAsync(alteracao));

        await RegistrarAsync(inicio, enviados: itens.Count, recebidos: 0, conflitos: itens.Count(i => i.Status == StatusItemSync.Conflito));
        return new RespostaPush(pedido.LoteId, itens);
    }

    public async Task<RespostaPull> EnviarAsync(long desde, int limite)
    {
        var atual = await db.SyncContador.Select(c => c.Valor).FirstAsync();

        // Se o servidor voltou de um backup, a versão do app pode estar "no futuro": manda tudo de novo.
        desde = desde > atual ? 0 : desde;
        limite = Math.Clamp(limite, 1, 2000);

        var registros = new List<RegistroSync>();
        foreach (var tipo in EntidadesSync.EmOrdem)
            registros.AddRange(await (Task<List<RegistroSync>>)_lerGenerico.MakeGenericMethod(tipo).Invoke(this, [desde, limite])!);

        var pagina = registros.OrderBy(r => r.SyncVersion).Take(limite).ToList();

        if (pagina.Count > 0)
            await RegistrarAsync(relogio.GetUtcNow().UtcDateTime, enviados: 0, recebidos: pagina.Count, conflitos: 0);

        return new RespostaPull(pagina.Count > 0 ? pagina[^1].SyncVersion : atual, registros.Count > limite, await negocio.ObterAsync(), pagina);
    }

    async Task<List<RegistroSync>> LerAsync<T>(long desde, int limite) where T : EntidadeSincronizavel =>
        [.. (await db.Set<T>().IgnoreQueryFilters().AsNoTracking()
                .Where(e => e.SyncVersion > desde)
                .OrderBy(e => e.SyncVersion)
                .Take(limite + 1)
                .ToListAsync())
            .Select(e => new RegistroSync(typeof(T).Name, e.Id, e.SyncVersion, JsonSerializer.SerializeToElement(e, JsonSync.Opcoes)))];

    async Task RegistrarAsync(DateTime inicio, int enviados, int recebidos, int conflitos)
    {
        var dispositivoId = usuario.DispositivoId!.Value;
        db.ChangeTracker.Clear();

        db.SyncLogs.Add(new SyncLog { DispositivoId = dispositivoId, Inicio = inicio, Fim = relogio.GetUtcNow().UtcDateTime, Enviados = enviados, Recebidos = recebidos, Conflitos = conflitos });
        (await db.Dispositivos.FirstAsync(d => d.Id == dispositivoId)).UltimaSincronizacao = relogio.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync();

        await registrador.RegistrarAsync(AcaoAuditoria.Sincronizou, nameof(Dispositivo), dispositivoId, new { Enviados = enviados, Recebidos = recebidos, Conflitos = conflitos });
    }
}
