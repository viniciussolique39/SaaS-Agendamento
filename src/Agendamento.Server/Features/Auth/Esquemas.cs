namespace AgendamentoLocal.Server.Features.Auth;

public static class Esquemas
{
    public const string Cookie = "Cookies";
    public const string Dispositivo = "Dispositivo";

    // Escolhe entre cookie (portal) e token Bearer (app) olhando o cabeçalho.
    public const string Automatico = "Automatico";
}
