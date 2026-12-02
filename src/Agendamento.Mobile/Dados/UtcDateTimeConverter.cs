using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AgendamentoLocal.Mobile.Dados;

public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    valor => valor.Kind == DateTimeKind.Local ? valor.ToUniversalTime() : valor,
    valor => DateTime.SpecifyKind(valor, DateTimeKind.Utc));
