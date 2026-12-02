namespace AgendamentoLocal.Shared.Comum;

public static class Telefone
{
    // Guardado só com dígitos para a busca funcionar com ou sem máscara.
    public static string? Normalizar(string? telefone) =>
        string.IsNullOrWhiteSpace(telefone) ? null : new string([.. telefone.Where(char.IsDigit)]);

    public static string Formatar(string? telefone) => Normalizar(telefone) switch
    {
        null => "",
        { Length: 11 } t => $"({t[..2]}) {t[2..7]}-{t[7..]}",
        { Length: 10 } t => $"({t[..2]}) {t[2..6]}-{t[6..]}",
        var t => t
    };
}
