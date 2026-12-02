using System.Net;
using System.Net.Sockets;

namespace AgendamentoLocal.Mobile.Sincronizacao;

/// <summary>O app só conversa com servidores da rede local (o HTTP sem TLS nunca sai para a internet).</summary>
public static class EnderecoLocal
{
    public static bool EhRedeLocal(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return false;

        if (uri.IsLoopback || uri.Host.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
            return true;

        return IPAddress.TryParse(uri.Host, out var ip) && Privado(ip);
    }

    static bool Privado(IPAddress ip)
    {
        if (ip.AddressFamily != AddressFamily.InterNetwork)
            return ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6UniqueLocal;

        var b = ip.GetAddressBytes();

        return b[0] == 10 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254);
    }
}
