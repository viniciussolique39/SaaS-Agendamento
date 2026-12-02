using AgendamentoLocal.Server.Dados;

namespace AgendamentoLocal.Server.Features.Comum;

public sealed class FusoHorarioNegocio(AgendamentoDbContext db)
{
    public const string Padrao = "America/Campo_Grande";

    TimeZoneInfo? _fuso;

    public async Task<TimeZoneInfo> ObterAsync() => _fuso ??= Converter(await db.Negocios.Select(n => n.FusoHorario).FirstOrDefaultAsync());

    public static TimeZoneInfo Converter(string? id) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(id ?? Padrao, out var fuso) ? fuso : TimeZoneInfo.FindSystemTimeZoneById(Padrao);
}
