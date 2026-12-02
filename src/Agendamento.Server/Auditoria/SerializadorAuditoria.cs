using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgendamentoLocal.Server.Dados;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace AgendamentoLocal.Server.Auditoria;

public static class SerializadorAuditoria
{
    const string ValorOculto = "***";

    static readonly JsonSerializerOptions _json = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string? Antes(EntityEntry entrada) =>
        entrada.State == EntityState.Added ? null : Serializar(CamposAlterados(entrada), p => p.OriginalValue);

    public static string Depois(EntityEntry entrada) =>
        entrada.State == EntityState.Added
            ? Serializar(CamposDeNegocio(entrada).Where(p => p.CurrentValue is not null), p => p.CurrentValue)
            : Serializar(CamposAlterados(entrada), p => p.CurrentValue);

    public static IEnumerable<PropertyEntry> CamposAlterados(EntityEntry entrada) =>
        CamposDeNegocio(entrada).Where(p => p.IsModified && !Equals(p.OriginalValue, p.CurrentValue));

    static IEnumerable<PropertyEntry> CamposDeNegocio(EntityEntry entrada) =>
        entrada.Properties.Where(p => !CamposControle.Contem(p.Metadata.Name));

    static string Serializar(IEnumerable<PropertyEntry> campos, Func<PropertyEntry, object?> valor) =>
        JsonSerializer.Serialize(campos.ToDictionary(p => p.Metadata.Name, p => Sensivel(p) ? ValorOculto : valor(p)), _json);

    static bool Sensivel(PropertyEntry campo) =>
        campo.Metadata.PropertyInfo?.IsDefined(typeof(SensivelAttribute)) == true;
}
