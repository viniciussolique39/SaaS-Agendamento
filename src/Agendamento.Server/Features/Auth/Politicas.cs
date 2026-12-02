namespace AgendamentoLocal.Server.Features.Auth;

public static class Politicas
{
    // Logado, mesmo que ainda precise trocar a senha (só para login, logout e troca de senha).
    public const string Autenticado = nameof(Autenticado);

    // Administrador e Recepção: cadastros e agenda de todos.
    public const string Gestao = nameof(Gestao);

    public const string Administrador = nameof(Administrador);

    // Só o app pareado (token Bearer do dispositivo) sincroniza.
    public const string Dispositivo = nameof(Dispositivo);
}
