using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace AgendamentoLocal.Instalacao;

public static class RedeLocal
{
    public static List<string> EnderecosIPv4() =>
    [
        .. NetworkInterface.GetAllNetworkInterfaces()
            .Where(i => i.OperationalStatus == OperationalStatus.Up && i.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(i => i.GetIPProperties().UnicastAddresses)
            .Where(e => e.Address.AddressFamily == AddressFamily.InterNetwork && !e.Address.ToString().StartsWith("169.254."))
            .Select(e => e.Address.ToString())
            .Distinct()
    ];
}
