using System.Text.Json;
using System.Text.Json.Serialization;

namespace AgendamentoLocal.Shared.Sincronizacao;

/// <summary>O mesmo formato JSON dos dois lados (camelCase, enums como texto).</summary>
public static class JsonSync
{
    public static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
}
