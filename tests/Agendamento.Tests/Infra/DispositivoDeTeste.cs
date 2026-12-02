using System.Net.Http.Headers;
using System.Text.Json;
using AgendamentoLocal.Server.Features.Sync;
using AgendamentoLocal.Shared.Contratos.Sync;
using AgendamentoLocal.Shared.Contratos.Usuarios;
using AgendamentoLocal.Shared.Sincronizacao;

namespace AgendamentoLocal.Tests.Infra;

/// <summary>Um "celular" pareado de verdade com o servidor de teste, falando com a API de sincronização.</summary>
public sealed class DispositivoDeTeste(HttpClient http, RespostaPareamento pareamento)
{
    public RespostaPareamento Pareamento { get; } = pareamento;

    public static async Task<DispositivoDeTeste> ParearAsync(ApiDeTeste api, HttpClient admin, PerfilUsuario perfil = PerfilUsuario.Recepcao, Guid? profissionalId = null)
    {
        var login = $"cel{Guid.NewGuid():N}"[..12];
        var usuario = await (await admin.PostarAsync("/api/usuarios", new NovoUsuario("Celular", login, "inicial1", perfil, profissionalId))).LerAsync<UsuarioDto>();
        var convite = await (await admin.PostarAsync("/api/dispositivos/convite", new NovoConvite(usuario.Id, "http://localhost:3030"))).LerAsync<ConvitePareamento>();
        var resposta = await (await api.NovoCliente().PostarAsync("/api/sync/parear", new PedidoPareamento(convite.Codigo, Guid.NewGuid().ToString(), "Celular de teste", "Pixel"))).LerAsync<RespostaPareamento>();

        var http = api.NovoCliente();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", resposta.Token);

        return new DispositivoDeTeste(http, resposta);
    }

    public HttpClient Http => http;

    public async Task<RespostaPush> EnviarAsync(Guid loteId, params EntidadeSincronizavel[] entidades) =>
        await (await http.PostarAsync("/api/sync/push", new PedidoPush(loteId, [.. entidades.Select(Alteracao)]))).LerAsync<RespostaPush>();

    public Task<RespostaPull> PuxarAsync(long desde, int limite = 500) => http.ObterAsync<RespostaPull>($"/api/sync/pull?desde={desde}&limite={limite}");

    static AlteracaoSync Alteracao(EntidadeSincronizavel e) => new(e.GetType().Name, e.Id, JsonSerializer.SerializeToElement(e, e.GetType(), JsonSync.Opcoes));
}
