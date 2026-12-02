using System.Globalization;
using AgendamentoLocal.Shared.Contratos.Clientes;
using AgendamentoLocal.Shared.Contratos.Importacao;

namespace AgendamentoLocal.Server.Features.Importacao;

/// <summary>Converte uma linha da planilha em cliente, segundo o mapeamento de colunas escolhido na tela.</summary>
public static class LinhaCliente
{
    static readonly string[] _formatosData = ["dd/MM/yyyy", "d/M/yyyy", "dd/MM/yy", "yyyy-MM-dd", "dd-MM-yyyy"];

    public static Resultado<SalvarCliente> Converter(string[] linha, Dictionary<string, int?> mapeamento)
    {
        string? Campo(string nome) => mapeamento.GetValueOrDefault(nome) is { } indice && indice < linha.Length && !string.IsNullOrWhiteSpace(linha[indice]) ? linha[indice].Trim() : null;

        if (Campo(CamposImportacao.Nome) is not { } nome)
            return Erro.Validacao("Nome em branco.");

        if (!LerData(Campo(CamposImportacao.Nascimento), out var nascimento))
            return Erro.Validacao($"Data de nascimento inválida: \"{Campo(CamposImportacao.Nascimento)}\".");

        var cliente = new SalvarCliente(nome, Campo(CamposImportacao.Telefone), Campo(CamposImportacao.Email), nascimento, Campo(CamposImportacao.Observacoes));

        return Portal.Validacao.PrimeiroErro(cliente) is { } erro ? Erro.Validacao(erro) : cliente;
    }

    public static Dictionary<string, int?> SugerirMapeamento(IReadOnlyList<string> colunas) =>
        CamposImportacao.Todos.ToDictionary(campo => campo, campo => Indice(colunas, Sinonimos(campo)));

    static bool LerData(string? texto, out DateOnly? data)
    {
        data = null;

        if (texto is null)
            return true;

        // Planilhas guardam datas como número de dias desde 1900 (data serial do Excel).
        if (double.TryParse(texto, NumberStyles.Float, CultureInfo.InvariantCulture, out var serial) && serial is > 1 and < 80000)
        {
            data = DateOnly.FromDateTime(DateTime.FromOADate(serial));
            return true;
        }

        var ok = DateOnly.TryParseExact(texto, _formatosData, CultureInfo.InvariantCulture, DateTimeStyles.None, out var lida);
        data = ok ? lida : null;
        return ok;
    }

    static int? Indice(IReadOnlyList<string> colunas, string[] sinonimos)
    {
        for (var i = 0; i < colunas.Count; i++)
        {
            var normalizada = Normalizar(colunas[i]);

            if (sinonimos.Any(s => normalizada.Contains(s)))
                return i;
        }

        return null;
    }

    static string[] Sinonimos(string campo) => campo switch
    {
        CamposImportacao.Nome => ["nome", "cliente"],
        CamposImportacao.Telefone => ["telefone", "celular", "whatsapp", "fone", "contato"],
        CamposImportacao.Email => ["email", "e-mail"],
        CamposImportacao.Nascimento => ["nascimento", "aniversario", "data de nasc", "nasc"],
        _ => ["observ", "obs", "nota", "anotac"]
    };

    static string Normalizar(string texto) =>
        new string([.. texto.Normalize(System.Text.NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)]).ToLowerInvariant().Trim();
}
