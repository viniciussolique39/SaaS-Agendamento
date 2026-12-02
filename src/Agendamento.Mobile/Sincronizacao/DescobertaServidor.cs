using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using AgendamentoLocal.Shared.Contratos.Sync;
using AgendamentoLocal.Shared.Sincronizacao;

namespace AgendamentoLocal.Mobile.Sincronizacao;

/// <summary>Acha o servidor pareado: primeiro no último endereço conhecido, depois por broadcast UDP na rede Wi-Fi.</summary>
public sealed class DescobertaServidor(ApiServidor api, IBloqueioMulticast multicast)
{
    public const int PortaUdp = 3031;
    static readonly TimeSpan _espera = TimeSpan.FromSeconds(3);

    public async Task<string?> LocalizarAsync(ConfiguracaoSync config, CancellationToken parar)
    {
        if (config.Url is { } url && (await api.PingAsync(url, parar))?.ServerId == config.ServerId)
            return url;

        return await ProcurarNaRedeAsync(config.ServerId, parar);
    }

    async Task<string?> ProcurarNaRedeAsync(Guid? serverId, CancellationToken parar)
    {
        using var bloqueio = multicast.Adquirir();
        using var udp = new UdpClient { EnableBroadcast = true };
        using var tempo = CancellationTokenSource.CreateLinkedTokenSource(parar);
        tempo.CancelAfter(_espera);

        try
        {
            await udp.SendAsync(Encoding.UTF8.GetBytes(RespostaDescoberta.Pergunta), new IPEndPoint(IPAddress.Broadcast, PortaUdp), tempo.Token);
            return await EsperarRespostaAsync(udp, serverId, tempo.Token);
        }
        catch (Exception erro) when (erro is OperationCanceledException or SocketException)
        {
            return null;
        }
    }

    // Só aceita o servidor em que o app foi pareado (pode haver outro negócio na mesma rede).
    static async Task<string?> EsperarRespostaAsync(UdpClient udp, Guid? serverId, CancellationToken parar)
    {
        while (true)
        {
            var pacote = await udp.ReceiveAsync(parar);
            var resposta = JsonSerializer.Deserialize<RespostaDescoberta>(pacote.Buffer, JsonSync.Opcoes);

            if (resposta is not null && (serverId is null || resposta.ServerId == serverId))
                return $"http://{pacote.RemoteEndPoint.Address}:{resposta.Porta}";
        }
    }
}
