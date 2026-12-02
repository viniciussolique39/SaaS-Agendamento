namespace AgendamentoLocal.Instalacao;

/// <summary>Regras de entrada só para a rede local (localsubnet): o servidor nunca fica exposto à internet.</summary>
public sealed class Firewall(ComandoWindows comando)
{
    public static string NomeRegraPortal(int porta) => $"Agendamento - Portal e API (TCP {porta})";

    public static string NomeRegraDescoberta(int porta) => $"Agendamento - Descoberta na rede (UDP {porta})";

    public void Liberar(int portaTcp, int portaUdp)
    {
        Remover(portaTcp, portaUdp);
        Adicionar(NomeRegraPortal(portaTcp), "TCP", portaTcp);
        Adicionar(NomeRegraDescoberta(portaUdp), "UDP", portaUdp);
    }

    public void Remover(int portaTcp, int portaUdp)
    {
        comando.Executar("netsh", "advfirewall", "firewall", "delete", "rule", $"name={NomeRegraPortal(portaTcp)}");
        comando.Executar("netsh", "advfirewall", "firewall", "delete", "rule", $"name={NomeRegraDescoberta(portaUdp)}");
    }

    void Adicionar(string nome, string protocolo, int porta) =>
        comando.ExecutarOuFalhar("netsh", "advfirewall", "firewall", "add", "rule", $"name={nome}", "dir=in", "action=allow",
            $"protocol={protocolo}", $"localport={porta}", "remoteip=localsubnet", "profile=any");
}
