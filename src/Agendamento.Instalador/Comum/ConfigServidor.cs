using System.Text.Json;

namespace AgendamentoLocal.Instalacao;

/// <summary>Lê as portas do appsettings.json instalado (ou usa as padrão).</summary>
public sealed record ConfigServidor(int Porta, int PortaDescoberta)
{
    public static ConfigServidor Ler(string arquivo)
    {
        if (!File.Exists(arquivo))
            return new(3030, 3031);

        using var json = JsonDocument.Parse(File.ReadAllText(arquivo), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
        var secao = json.RootElement.TryGetProperty("Agendamento", out var s) ? s : default;

        return new(Inteiro(secao, "Porta", 3030), Inteiro(secao, "PortaDescoberta", 3031));
    }

    static int Inteiro(JsonElement secao, string nome, int padrao) =>
        secao.ValueKind == JsonValueKind.Object && secao.TryGetProperty(nome, out var valor) && valor.TryGetInt32(out var numero) ? numero : padrao;
}
