using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Shared.Contratos.Importacao;
using Microsoft.Extensions.Caching.Memory;

namespace AgendamentoLocal.Server.Features.Importacao;

/// <summary>Importação em dois passos: prévia (colunas e mapeamento) e confirmação (grava, pulando duplicados pelo telefone).</summary>
public sealed class ImportacaoClientesService(AgendamentoDbContext db, IMemoryCache cache, UsuarioAtual usuario, TimeProvider relogio)
{
    const int TamanhoAmostra = 20;
    static readonly TimeSpan _validadePrevia = TimeSpan.FromMinutes(30);

    sealed record Planilha(string Arquivo, List<string[]> Linhas);

    public Resultado<PreviaImportacao> Previa(Stream arquivo, string nome)
    {
        List<string[]> linhas;

        try
        {
            linhas = LeitorPlanilha.Ler(arquivo, nome);
        }
        catch (Exception erro) when (erro is FormatException or InvalidDataException or System.Xml.XmlException)
        {
            return Erro.Validacao(erro is FormatException ? erro.Message : "Não foi possível ler a planilha. Confira se o arquivo não está corrompido.");
        }

        if (linhas.Count < 2)
            return Erro.Validacao("A planilha precisa ter um cabeçalho e pelo menos uma linha de cliente.");

        var id = Guid.NewGuid();
        cache.Set(id, new Planilha(nome, linhas), _validadePrevia);

        List<string> colunas = [.. linhas[0]];
        return new PreviaImportacao(id, nome, colunas, [.. linhas.Skip(1).Take(TamanhoAmostra).Select(l => l.ToList())], linhas.Count - 1, LinhaCliente.SugerirMapeamento(colunas));
    }

    public async Task<Resultado<ResultadoImportacao>> ConfirmarAsync(ConfirmarImportacao pedido)
    {
        if (!cache.TryGetValue(pedido.Id, out Planilha? planilha) || planilha is null)
            return Erro.Validacao("A prévia expirou. Envie a planilha de novo.");

        if (pedido.Mapeamento.GetValueOrDefault(CamposImportacao.Nome) is null)
            return Erro.Validacao("Escolha qual coluna tem o nome do cliente.");

        var resultado = await ImportarAsync(planilha, pedido.Mapeamento);
        cache.Remove(pedido.Id);

        return resultado;
    }

    async Task<ResultadoImportacao> ImportarAsync(Planilha planilha, Dictionary<string, int?> mapeamento)
    {
        var telefones = (await db.Clientes.IgnoreQueryFilters().Where(c => c.Telefone != null).Select(c => c.Telefone!).ToListAsync()).ToHashSet();
        var (importadas, duplicadas, erros) = (0, 0, new List<ErroImportacao>());

        foreach (var (linha, numero) in planilha.Linhas.Skip(1).Select((l, i) => (l, i + 2)).Where(x => x.l.Any(c => c.Length > 0)))
        {
            var cliente = LinhaCliente.Converter(linha, mapeamento);

            if (!cliente.Sucesso)
            {
                erros.Add(new ErroImportacao(numero, cliente.Erro.Mensagem));
                continue;
            }

            var telefone = Telefone.Normalizar(cliente.Valor.Telefone);

            if (telefone is not null && !telefones.Add(telefone))
            {
                duplicadas++;
                continue;
            }

            db.Clientes.Add(new Cliente { Nome = cliente.Valor.Nome, Telefone = telefone, Email = cliente.Valor.Email?.ToLowerInvariant(), Nascimento = cliente.Valor.Nascimento, Observacoes = cliente.Valor.Observacoes });
            importadas++;
        }

        db.ImportacoesLog.Add(new ImportacaoLog { Arquivo = planilha.Arquivo, UsuarioId = usuario.Id!.Value, Data = relogio.GetUtcNow().UtcDateTime, Importadas = importadas, Duplicadas = duplicadas, ComErro = erros.Count });
        await db.SaveChangesAsync();

        return new ResultadoImportacao(importadas, duplicadas, erros);
    }
}
