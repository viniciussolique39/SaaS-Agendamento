using System.Text.Json;
using AgendamentoLocal.Shared.Contratos.Clientes;

namespace AgendamentoLocal.Server.Features.Clientes;

/// <summary>Transforma um registro "Alterou" do AuditLog em uma linha por campo (de quê para quê).</summary>
public static class AlteracoesAuditoria
{
    public static IEnumerable<AlteracaoCadastro> Expandir(AuditLog registro)
    {
        var antes = Ler(registro.Antes);
        var depois = Ler(registro.Depois);

        return depois.Keys.Select(campo => new AlteracaoCadastro(
            registro.DataHora, registro.UsuarioNome, campo, antes.GetValueOrDefault(campo), depois[campo]));
    }

    static Dictionary<string, string?> Ler(string? json) =>
        json is null
            ? []
            : JsonDocument.Parse(json).RootElement.EnumerateObject()
                .ToDictionary(p => p.Name, p => p.Value.ValueKind == JsonValueKind.Null ? null : p.Value.ToString());
}
