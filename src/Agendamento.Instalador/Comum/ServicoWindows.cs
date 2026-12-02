using System.ServiceProcess;

namespace AgendamentoLocal.Instalacao;

public sealed class ServicoWindows(ComandoWindows comando)
{
    static readonly TimeSpan _espera = TimeSpan.FromSeconds(60);

    public static bool Existe() => ServiceController.GetServices().Any(s => s.ServiceName == Locais.NomeServico);

    public void Parar()
    {
        if (!Existe())
            return;

        using var servico = new ServiceController(Locais.NomeServico);

        if (servico.Status is ServiceControllerStatus.Stopped)
            return;

        servico.Stop();
        servico.WaitForStatus(ServiceControllerStatus.Stopped, _espera);
    }

    public void Iniciar()
    {
        using var servico = new ServiceController(Locais.NomeServico);
        servico.Start();
        servico.WaitForStatus(ServiceControllerStatus.Running, _espera);
    }

    public void Registrar()
    {
        var caminho = $"\"{Path.Combine(Locais.Servidor, Locais.Executavel)}\"";

        if (Existe())
            comando.ExecutarOuFalhar("sc.exe", "config", Locais.NomeServico, "binPath=", caminho, "start=", "delayed-auto", "DisplayName=", Locais.NomeExibicao);
        else
            comando.ExecutarOuFalhar("sc.exe", "create", Locais.NomeServico, "binPath=", caminho, "start=", "delayed-auto", "DisplayName=", Locais.NomeExibicao, "obj=", "LocalSystem");

        comando.ExecutarOuFalhar("sc.exe", "description", Locais.NomeServico, Locais.Descricao);

        // Reinicia após 1 minuto na 1ª, 2ª e demais falhas; zera a contagem depois de 1 dia sem falhar.
        comando.ExecutarOuFalhar("sc.exe", "failure", Locais.NomeServico, "reset=", "86400", "actions=", "restart/60000/restart/60000/restart/60000");
        comando.ExecutarOuFalhar("sc.exe", "failureflag", Locais.NomeServico, "1");
    }

    public void Remover()
    {
        if (!Existe())
            return;

        Parar();
        comando.ExecutarOuFalhar("sc.exe", "delete", Locais.NomeServico);
    }
}
