using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace AgendamentoLocal.Server.Features.Importacao;

/// <summary>Lê a primeira aba de um .xlsx ou um .csv como linhas de texto. Sem dependências externas.</summary>
public static class LeitorPlanilha
{
    static readonly XNamespace _ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    public static List<string[]> Ler(Stream arquivo, string nome) =>
        Path.GetExtension(nome).ToLowerInvariant() switch
        {
            ".xlsx" => LerXlsx(arquivo),
            ".csv" => LerCsv(arquivo),
            _ => throw new FormatException("Formato não suportado. Envie uma planilha .xlsx ou .csv.")
        };

    static List<string[]> LerXlsx(Stream arquivo)
    {
        using var zip = new ZipArchive(arquivo, ZipArchiveMode.Read);
        var textos = TextosCompartilhados(zip);
        var aba = zip.GetEntry("xl/worksheets/sheet1.xml") ?? zip.Entries.First(e => e.FullName.StartsWith("xl/worksheets/sheet"));

        using var leitor = aba.Open();
        return [.. XDocument.Load(leitor).Descendants(_ns + "row").Select(linha => Celulas(linha, textos))];
    }

    static string[] Celulas(XElement linha, List<string> textos)
    {
        var celulas = linha.Elements(_ns + "c").Select(c => (Coluna: Coluna((string?)c.Attribute("r")), Valor: Valor(c, textos))).ToList();
        var resultado = new string[celulas.Count == 0 ? 0 : celulas.Max(c => c.Coluna) + 1];

        foreach (var (coluna, valor) in celulas)
            resultado[coluna] = valor;

        return [.. resultado.Select(v => v ?? "")];
    }

    static string Valor(XElement celula, List<string> textos) => (string?)celula.Attribute("t") switch
    {
        "s" => textos[int.Parse(celula.Element(_ns + "v")!.Value)],
        "inlineStr" => string.Concat(celula.Descendants(_ns + "t").Select(t => t.Value)),
        _ => celula.Element(_ns + "v")?.Value ?? ""
    };

    static List<string> TextosCompartilhados(ZipArchive zip)
    {
        if (zip.GetEntry("xl/sharedStrings.xml") is not { } entrada)
            return [];

        using var leitor = entrada.Open();
        return [.. XDocument.Load(leitor).Root!.Elements(_ns + "si").Select(si => string.Concat(si.Descendants(_ns + "t").Select(t => t.Value)))];
    }

    // "B12" -> 1 (as letras indicam a coluna, começando em A = 0).
    static int Coluna(string? referencia) =>
        (referencia ?? "A").TakeWhile(char.IsLetter).Aggregate(0, (total, letra) => total * 26 + (char.ToUpperInvariant(letra) - 'A' + 1)) - 1;

    static List<string[]> LerCsv(Stream arquivo)
    {
        var texto = Decodificar(arquivo);
        var linhas = texto.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
        var separador = linhas.Length > 0 && linhas[0].Count(c => c == ';') >= linhas[0].Count(c => c == ',') ? ';' : ',';

        return [.. linhas.Select(l => DividirCsv(l, separador))];
    }

    // Excel em português salva CSV em Windows-1252; se não for UTF-8 válido, lê como Latin-1.
    static string Decodificar(Stream arquivo)
    {
        using var memoria = new MemoryStream();
        arquivo.CopyTo(memoria);
        var bytes = memoria.ToArray();

        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes).TrimStart('﻿');
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(bytes);
        }
    }

    static string[] DividirCsv(string linha, char separador)
    {
        var campos = new List<string>();
        var atual = new StringBuilder();
        var entreAspas = false;

        for (var i = 0; i < linha.Length; i++)
        {
            var c = linha[i];

            if (c == '"' && entreAspas && i + 1 < linha.Length && linha[i + 1] == '"')
                atual.Append(linha[++i]);
            else if (c == '"')
                entreAspas = !entreAspas;
            else if (c == separador && !entreAspas)
                (campos, atual) = ([.. campos, atual.ToString()], new StringBuilder());
            else
                atual.Append(c);
        }

        campos.Add(atual.ToString());
        return [.. campos.Select(v => v.Trim())];
    }
}
