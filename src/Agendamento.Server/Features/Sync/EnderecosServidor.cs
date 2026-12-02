using System.Net.NetworkInformation;
using System.Net.Sockets;
using AgendamentoLocal.Server.Configuracao;

namespace AgendamentoLocal.Server.Features.Sync;

/// <summary>Endereços da rede local em que o celular pode achar este servidor (vão no QR Code).</summary>
public sealed class EnderecosServidor(OpcoesAgendamento opcoes)
{
    public List<string> Listar() =>
    [
        .. NetworkInterface.GetAllNetworkInterfaces()
            .Where(i => i.OperationalStatus == OperationalStatus.Up && i.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(i => i.GetIPProperties().UnicastAddresses)
            .Where(e => e.Address.AddressFamily == AddressFamily.InterNetwork && !e.Address.ToString().StartsWith("169.254."))
            .Select(e => $"http://{e.Address}:{opcoes.Porta}")
            .Distinct()
    ];
}
