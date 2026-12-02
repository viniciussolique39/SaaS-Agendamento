using System.Security.Principal;

namespace AgendamentoLocal.Instalacao;

public static class Administrador
{
    public static bool EstaComoAdministrador()
    {
        using var identidade = WindowsIdentity.GetCurrent();

        return new WindowsPrincipal(identidade).IsInRole(WindowsBuiltInRole.Administrator);
    }
}
