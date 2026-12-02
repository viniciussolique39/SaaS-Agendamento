using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AgendamentoLocal.Server.Dados.Conversores;

public sealed class VersoesCamposConverter() : ValueConverter<Dictionary<string, DateTime>, string>(
    versoes => JsonSerializer.Serialize(versoes, JsonSerializerOptions.Default),
    json => JsonSerializer.Deserialize<Dictionary<string, DateTime>>(json, JsonSerializerOptions.Default) ?? new());
