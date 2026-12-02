using AgendamentoLocal.Shared.Comum;

namespace AgendamentoLocal.Shared.Recibos;

/// <summary>Comprovante da comanda em PDF, igual no portal e no app.</summary>
public static class GeradorRecibo
{
    const double LarguraA4 = 595;
    const double AlturaA4 = 842;
    const double LarguraBobina = 226;

    public static byte[] Gerar(DadosRecibo recibo, FormatoRecibo formato)
    {
        var termica = formato == FormatoRecibo.Termica80mm;
        var pdf = new PdfSimples(termica ? LarguraBobina : LarguraA4, termica ? 10 : 50);
        var (titulo, texto) = termica ? (11d, 8d) : (18d, 11d);

        Cabecalho(pdf, recibo, titulo, texto);
        Itens(pdf, recibo, texto);
        Totais(pdf, recibo, texto);

        pdf.Espaco(texto);
        pdf.Texto("Obrigado pela preferência!", texto, alinhamento: Alinhamento.Centro);

        return pdf.Gerar(termica ? null : AlturaA4);
    }

    static void Cabecalho(PdfSimples pdf, DadosRecibo r, double titulo, double texto)
    {
        pdf.Texto(r.Negocio, titulo, negrito: true, Alinhamento.Centro);

        if (r.EnderecoNegocio is { } endereco)
            pdf.Texto(endereco, texto * 0.9, alinhamento: Alinhamento.Centro);

        if (r.TelefoneNegocio is { } telefone)
            pdf.Texto(Telefone.Formatar(telefone), texto * 0.9, alinhamento: Alinhamento.Centro);

        pdf.Linha();
        pdf.Texto(r.Numero is { } numero ? $"RECIBO Nº {numero:000000}" : "RECIBO PROVISÓRIO (número definido na sincronização)", texto, negrito: true);
        pdf.Texto($"Data: {r.EmitidoEmLocal.ToString("dd/MM/yyyy HH:mm", FormatoBrasil.Cultura)}", texto);
        pdf.Texto($"Cliente: {r.Cliente}", texto);

        if (r.Profissional is { } profissional)
            pdf.Texto($"Atendido por: {profissional}", texto);

        pdf.Linha();
    }

    static void Itens(PdfSimples pdf, DadosRecibo r, double texto)
    {
        foreach (var item in r.Itens)
        {
            var quantidade = item.Quantidade == 1 ? "" : $"{item.Quantidade:0.##} x {FormatoBrasil.Moeda(item.PrecoUnitario)}  ";
            pdf.Par($"{quantidade}{item.Descricao}", FormatoBrasil.Moeda(item.Total), texto);
        }

        pdf.Linha();
    }

    static void Totais(PdfSimples pdf, DadosRecibo r, double texto)
    {
        if (r.Desconto > 0)
        {
            pdf.Par("Subtotal", FormatoBrasil.Moeda(r.Subtotal), texto);
            pdf.Par("Desconto", $"- {FormatoBrasil.Moeda(r.Desconto)}", texto);
        }

        pdf.Par("TOTAL", FormatoBrasil.Moeda(r.Total), texto * 1.2, negrito: true);
        pdf.Espaco(texto / 2);

        foreach (var (forma, valor) in r.Pagamentos)
            pdf.Par(FormatoBrasil.Forma(forma), FormatoBrasil.Moeda(valor), texto);

        var troco = r.Pagamentos.Sum(p => p.Valor) - r.Total;

        if (troco > 0)
            pdf.Par("Troco", FormatoBrasil.Moeda(troco), texto);
    }
}
