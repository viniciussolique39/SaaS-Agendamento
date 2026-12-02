using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using AgendamentoLocal.Server.Configuracao;
using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Shared.Contratos.Sync;
using AgendamentoLocal.Shared.Sincronizacao;

namespace AgendamentoLocal.Server.Features.Sync;

/// <summary>Responde ao broadcast UDP do app ("onde está o servidor?") com o ServerId e a porta HTTP.</summary>
public sealed class DescobertaUdpWorker(OpcoesAgendamento opcoes, IServiceScopeFactory escopos, ILogger<DescobertaUdpWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken parar)
    {
        if (opcoes.PortaDescoberta <= 0)
            return;

        try
        {
            using var udp = new UdpClient(new IPEndPoint(IPAddress.Any, opcoes.PortaDescoberta));
            logger.LogInformation("Descoberta na rede ouvindo em UDP {Porta}.", opcoes.PortaDescoberta);

            while (!parar.IsCancellationRequested)
                await ResponderAsync(udp, await udp.ReceiveAsync(parar), parar);
        }
        catch (OperationCanceledException)
        {
        }
        catch (SocketException erro)
        {
            // Sem descoberta o app ainda conecta pelo IP salvo ou digitado; o servidor continua no ar.
            logger.LogError(erro, "Não foi possível abrir a porta UDP {Porta} para a descoberta na rede.", opcoes.PortaDescoberta);
        }
    }

    async Task ResponderAsync(UdpClient udp, UdpReceiveResult pacote, CancellationToken parar)
    {
        if (Encoding.UTF8.GetString(pacote.Buffer).Trim() != RespostaDescoberta.Pergunta)
            return;

        await using var escopo = escopos.CreateAsyncScope();
        var negocio = await escopo.ServiceProvider.GetRequiredService<AgendamentoDbContext>().Negocios.AsNoTracking().FirstAsync(parar);
        var resposta = new RespostaDescoberta(PingEndpoints.NomeServidor, negocio.ServerId, negocio.Nome, opcoes.Porta);

        await udp.SendAsync(JsonSerializer.SerializeToUtf8Bytes(resposta, JsonSync.Opcoes), pacote.RemoteEndPoint, parar);
    }
}
