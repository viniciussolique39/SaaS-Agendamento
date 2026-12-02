using System.Globalization;
using System.Text;

namespace AgendamentoLocal.Shared.Recibos;

/// <summary>
/// Gerador PDF mínimo (texto e linhas, fontes padrão Helvetica): sem dependências nativas, roda igual
/// no servidor Windows e no celular offline. Suficiente para um recibo; não é um motor de layout.
/// </summary>
public sealed class PdfSimples(double largura, double margem)
{
    readonly StringBuilder _conteudo = new();
    double _y;

    public double Largura { get; } = largura;
    public double AreaUtil => Largura - 2 * margem;

    public void Texto(string texto, double tamanho, bool negrito = false, Alinhamento alinhamento = Alinhamento.Esquerda)
    {
        foreach (var linha in Quebrar(texto, tamanho))
        {
            _y += tamanho * 1.35;
            Escrever(linha, tamanho, negrito, PosicaoX(linha, tamanho, alinhamento));
        }
    }

    /// <summary>Texto à esquerda e valor alinhado à direita na mesma linha (ex.: "Corte .... R$ 45,00").</summary>
    public void Par(string esquerda, string direita, double tamanho, bool negrito = false)
    {
        _y += tamanho * 1.35;
        Escrever(Cortar(esquerda, tamanho, AreaUtil - LarguraTexto(direita, tamanho) - 6), tamanho, negrito, margem);
        Escrever(direita, tamanho, negrito, margem + AreaUtil - LarguraTexto(direita, tamanho));
    }

    public void Linha(double espaco = 6)
    {
        _y += espaco;
        _conteudo.Append(Inv($"0.6 w {margem:0.##} {-_y:0.##} m {margem + AreaUtil:0.##} {-_y:0.##} l S\n"));
        _y += espaco;
    }

    public void Espaco(double pontos) => _y += pontos;

    /// <summary>Altura nula usa a altura do conteúdo (bobina térmica). A4 usa 842 pt.</summary>
    public byte[] Gerar(double? alturaPagina = null)
    {
        var altura = alturaPagina ?? _y + margem * 2;
        var fluxo = Encoding.Latin1.GetBytes($"1 0 0 1 0 {Inv($"{altura - margem:0.##}")} cm\n{_conteudo}");

        return MontarArquivo(altura, fluxo);
    }

    void Escrever(string texto, double tamanho, bool negrito, double x) =>
        _conteudo.Append(Inv($"BT /{(negrito ? "F2" : "F1")} {tamanho:0.##} Tf {x:0.##} {-_y:0.##} Td ({Escapar(texto)}) Tj ET\n"));

    double PosicaoX(string linha, double tamanho, Alinhamento alinhamento) => alinhamento switch
    {
        Alinhamento.Centro => margem + (AreaUtil - LarguraTexto(linha, tamanho)) / 2,
        Alinhamento.Direita => margem + AreaUtil - LarguraTexto(linha, tamanho),
        _ => margem
    };

    IEnumerable<string> Quebrar(string texto, double tamanho)
    {
        var linha = "";

        foreach (var palavra in texto.Split(' '))
        {
            var candidata = linha.Length == 0 ? palavra : $"{linha} {palavra}";

            if (LarguraTexto(candidata, tamanho) > AreaUtil && linha.Length > 0)
            {
                yield return linha;
                candidata = palavra;
            }

            linha = candidata;
        }

        yield return linha;
    }

    static string Cortar(string texto, double tamanho, double maximo)
    {
        if (LarguraTexto(texto, tamanho) <= maximo)
            return texto;

        while (texto.Length > 1 && LarguraTexto($"{texto}...", tamanho) > maximo)
            texto = texto[..^1];

        return $"{texto.TrimEnd()}...";
    }

    // Largura média da Helvetica (~0,52 em): boa o bastante para alinhar valores à direita.
    static double LarguraTexto(string texto, double tamanho) => texto.Length * tamanho * 0.52;

    static string Escapar(string texto) =>
        Normalizar(texto).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

    // As fontes padrão do PDF usam WinAnsi: acentos do português existem; travessões e aspas curvas viram ASCII.
    static string Normalizar(string texto) =>
        texto.Replace('–', '-').Replace('—', '-').Replace('“', '"').Replace('”', '"').Replace('’', '\'').Replace('…', '.').Replace(' ', ' ');

    byte[] MontarArquivo(double altura, byte[] fluxo)
    {
        var objetos = new List<byte[]>
        {
            Ascii("<< /Type /Catalog /Pages 2 0 R >>"),
            Ascii("<< /Type /Pages /Kids [3 0 R] /Count 1 >>"),
            Ascii(Inv($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {Largura:0.##} {altura:0.##}] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>")),
            Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"),
            Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"),
            Ascii($"<< /Length {fluxo.Length} >>\nstream\n").Concat(fluxo).Concat(Ascii("\nendstream")).ToArray()
        };

        return Serializar(objetos);
    }

    static byte[] Serializar(List<byte[]> objetos)
    {
        using var arquivo = new MemoryStream();
        var posicoes = new List<long>();
        arquivo.Write(Ascii("%PDF-1.4\n"));

        for (var i = 0; i < objetos.Count; i++)
        {
            posicoes.Add(arquivo.Position);
            arquivo.Write([.. Ascii($"{i + 1} 0 obj\n"), .. objetos[i], .. Ascii("\nendobj\n")]);
        }

        var xref = arquivo.Position;
        arquivo.Write(Ascii($"xref\n0 {objetos.Count + 1}\n0000000000 65535 f \n{string.Concat(posicoes.Select(p => $"{p:0000000000} 00000 n \n"))}"));
        arquivo.Write(Ascii($"trailer\n<< /Size {objetos.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n"));

        return arquivo.ToArray();
    }

    static byte[] Ascii(string texto) => Encoding.ASCII.GetBytes(texto);

    static string Inv(FormattableString texto) => texto.ToString(CultureInfo.InvariantCulture);
}
