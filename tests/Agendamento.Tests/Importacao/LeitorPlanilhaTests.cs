using System.IO.Compression;
using System.Text;
using AgendamentoLocal.Server.Features.Importacao;

namespace AgendamentoLocal.Tests.Importacao;

public sealed class LeitorPlanilhaTests
{
    [Fact]
    public void Xlsx_LeTextosCompartilhadosInlineENumeros()
    {
        using var arquivo = Xlsx(
            """<si><t>Nome</t></si><si><t>Telefone</t></si><si><r><t>João </t></r><r><t>da Silva</t></r></si>""",
            """
            <row r="1"><c r="A1" t="s"><v>0</v></c><c r="B1" t="s"><v>1</v></c><c r="C1" t="inlineStr"><is><t>Nascimento</t></is></c></row>
            <row r="2"><c r="A2" t="s"><v>2</v></c><c r="C2"><v>32947</v></c></row>
            """);

        var linhas = LeitorPlanilha.Ler(arquivo, "clientes.xlsx");

        Assert.Equal(["Nome", "Telefone", "Nascimento"], linhas[0]);
        Assert.Equal(["João da Silva", "", "32947"], linhas[1]);
    }

    [Fact]
    public void CsvDoExcelEmPortugues_UsaPontoEVirgulaELatin1EAspas()
    {
        var bytes = Encoding.Latin1.GetBytes("Nome;Observações\n\"Souza; José\";\"Disse \"\"oi\"\"\"\n");

        var linhas = LeitorPlanilha.Ler(new MemoryStream(bytes), "clientes.csv");

        Assert.Equal(["Nome", "Observações"], linhas[0]);
        Assert.Equal(["Souza; José", "Disse \"oi\""], linhas[1]);
    }

    [Fact]
    public void DataSerialDoExcel_ViraDataDeNascimento()
    {
        var mapeamento = LinhaCliente.SugerirMapeamento(["Nome", "Telefone", "Nascimento"]);

        var cliente = LinhaCliente.Converter(["João", "", "32947"], mapeamento);

        Assert.Equal(new DateOnly(1990, 3, 15), cliente.Valor!.Nascimento);
    }

    static MemoryStream Xlsx(string textos, string linhas)
    {
        const string ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var memoria = new MemoryStream();

        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, leaveOpen: true))
        {
            Escrever(zip, "xl/sharedStrings.xml", $"""<sst xmlns="{ns}">{textos}</sst>""");
            Escrever(zip, "xl/worksheets/sheet1.xml", $"""<worksheet xmlns="{ns}"><sheetData>{linhas}</sheetData></worksheet>""");
        }

        memoria.Position = 0;
        return memoria;
    }

    static void Escrever(ZipArchive zip, string caminho, string conteudo)
    {
        using var escritor = new StreamWriter(zip.CreateEntry(caminho).Open());
        escritor.Write(conteudo);
    }
}
