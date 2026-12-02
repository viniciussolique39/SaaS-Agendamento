namespace AgendamentoLocal.Server.Features.Relatorios;

/// <summary>Período em dias do fuso do negócio, convertido para o intervalo UTC usado no banco.</summary>
public sealed record PeriodoLocal(DateOnly De, DateOnly Ate, TimeZoneInfo Fuso)
{
    public DateTime InicioUtc => TimeZoneInfo.ConvertTimeToUtc(De.ToDateTime(TimeOnly.MinValue), Fuso);

    public DateTime FimUtc => TimeZoneInfo.ConvertTimeToUtc(Ate.AddDays(1).ToDateTime(TimeOnly.MinValue), Fuso);

    public bool Contem(DateTime utc) => utc >= InicioUtc && utc < FimUtc;

    public DateOnly DiaLocal(DateTime utc) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, Fuso));
}
