using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AgendamentoLocal.Server.Dados.Conversores;

// O SQLite não guarda o Kind; tudo é gravado em UTC e volta marcado como UTC.
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    valor => valor.Kind == DateTimeKind.Local ? valor.ToUniversalTime() : valor,
    valor => DateTime.SpecifyKind(valor, DateTimeKind.Utc));
