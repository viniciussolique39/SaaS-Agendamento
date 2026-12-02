namespace AgendamentoLocal.Server.Portal;

/// <summary>O banco guarda UTC; a tela sempre mostra e recebe o horário do fuso do negócio.</summary>
public static class HoraLocal
{
    public static DateTime ParaLocal(DateTime utc, TimeZoneInfo fuso) => TimeZoneInfo.ConvertTimeFromUtc(utc, fuso);

    public static DateTime ParaUtc(DateOnly data, TimeOnly hora, TimeZoneInfo fuso) =>
        TimeZoneInfo.ConvertTimeToUtc(data.ToDateTime(hora, DateTimeKind.Unspecified), fuso);

    public static DateTime ParaUtc(DateTime local, TimeZoneInfo fuso) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), fuso);

    public static DateOnly Hoje(TimeZoneInfo fuso) => DateOnly.FromDateTime(ParaLocal(DateTime.UtcNow, fuso));

    public static string Formatar(DateTime utc, TimeZoneInfo fuso, string formato = "dd/MM/yyyy HH:mm") =>
        ParaLocal(utc, fuso).ToString(formato, FormatoBrasil.Cultura);
}
