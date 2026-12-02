using System.Collections.ObjectModel;
using System.Globalization;
using AgendamentoLocal.Mobile.Servicos;
using AgendamentoLocal.Mobile.ViewModels.Infra;
using AgendamentoLocal.Shared.Contratos.Comandas;
using AgendamentoLocal.Shared.Recibos;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AgendamentoLocal.Mobile.ViewModels.Comandas;

public sealed partial class ComandaViewModel(
    ComandasLocais comandas, CatalogoLocal catalogo, CatalogoProdutos produtos, IDialogos dialogos, ICompartilhamento compartilhamento) : ObservableObject
{
    static readonly FormaPagamento[] _formas = Enum.GetValues<FormaPagamento>();

    [ObservableProperty] public partial ComandaDto? Comanda { get; set; }
    [ObservableProperty] public partial string Resumo { get; set; } = "";
    [ObservableProperty] public partial bool Aberta { get; set; }

    public ObservableCollection<string> Itens { get; } = [];

    public async Task CarregarAsync(Guid id)
    {
        Comanda = await comandas.ObterAsync(id);

        if (Comanda is not { } c)
            return;

        Aberta = c.Status == StatusComanda.Aberta;
        Itens.Clear();
        c.Itens.ForEach(i => Itens.Add($"{(i.Quantidade == 1 ? "" : $"{i.Quantidade:0.##} x ")}{i.Descricao} · {FormatoBrasil.Moeda(i.Total)}"));
        Resumo = Aberta
            ? $"Subtotal {FormatoBrasil.Moeda(c.Subtotal)}"
            : $"Total {FormatoBrasil.Moeda(c.Total)} · {(c.ReciboNumero is { } n ? $"recibo nº {n:000000}" : "recibo provisório (sincronize para numerar)")}";
    }

    [RelayCommand]
    async Task AdicionarServicoAsync()
    {
        var servicos = await catalogo.ServicosAsync();
        var escolha = await dialogos.EscolherAsync("Serviço", [.. servicos.Select(s => $"{s.Nome} · {FormatoBrasil.Moeda(s.Preco)}")]);

        if (servicos.FirstOrDefault(s => escolha?.StartsWith(s.Nome + " ·") == true) is { } servico)
            await AdicionarAsync(TipoItemComanda.Servico, servico.Id, 1);
    }

    [RelayCommand]
    async Task AdicionarProdutoAsync()
    {
        var lista = await produtos.ListarAsync();
        var escolha = await dialogos.EscolherAsync("Produto", [.. lista.Select(p => $"{p.Nome} · {FormatoBrasil.Moeda(p.Preco)}")]);

        if (lista.FirstOrDefault(p => escolha?.StartsWith(p.Nome + " ·") == true) is not { } produto)
            return;

        var quantidade = await dialogos.PerguntarAsync("Quantidade", produto.Nome, "1", numerico: true);

        if (decimal.TryParse(quantidade, NumberStyles.Number, FormatoBrasil.Cultura, out var qtd))
            await AdicionarAsync(TipoItemComanda.Produto, produto.Id, qtd);
    }

    [RelayCommand]
    async Task FecharAsync()
    {
        var desconto = Ler(await dialogos.PerguntarAsync("Desconto", "Desconto na comanda (R$)", "0", numerico: true)) ?? 0;
        var total = Math.Max(0, Comanda!.Subtotal - desconto);
        var pagamentos = await PerguntarPagamentosAsync(total);

        if (pagamentos.Count == 0)
            return;

        var resultado = await comandas.FecharAsync(Comanda.Id, desconto, pagamentos);

        if (!resultado.Sucesso)
            await dialogos.AvisarAsync(resultado.Erro.Mensagem);

        await CarregarAsync(Comanda.Id);
    }

    [RelayCommand]
    async Task CompartilharReciboAsync(string formato)
    {
        var tipo = formato == "termica" ? FormatoRecibo.Termica80mm : FormatoRecibo.A4;

        if (await comandas.ReciboAsync(Comanda!.Id, tipo) is { } pdf)
            await compartilhamento.CompartilharAsync("Recibo", pdf, $"recibo-{Comanda.ReciboNumero?.ToString("000000") ?? "provisorio"}.pdf", "application/pdf");
    }

    // Pagamento dividido: pergunta forma e valor até cobrir o total (dinheiro pode passar, com troco).
    async Task<List<(decimal, FormaPagamento)>> PerguntarPagamentosAsync(decimal total)
    {
        var pagamentos = new List<(decimal Valor, FormaPagamento Forma)>();

        while (pagamentos.Sum(p => p.Valor) < total)
        {
            var falta = total - pagamentos.Sum(p => p.Valor);
            var forma = await dialogos.EscolherAsync($"Falta {FormatoBrasil.Moeda(falta)}: forma de pagamento", [.. _formas.Select(FormatoBrasil.Forma)]);

            if (forma is null || Ler(await dialogos.PerguntarAsync(forma, "Valor (R$)", falta.ToString("0.00", FormatoBrasil.Cultura), numerico: true)) is not { } valor)
                return [];

            pagamentos.Add((valor, _formas.First(f => FormatoBrasil.Forma(f) == forma)));
        }

        return pagamentos;
    }

    async Task AdicionarAsync(TipoItemComanda tipo, Guid id, decimal quantidade)
    {
        var resultado = await comandas.AdicionarItemAsync(Comanda!.Id, tipo, id, quantidade);

        if (!resultado.Sucesso)
            await dialogos.AvisarAsync(resultado.Erro.Mensagem);

        await CarregarAsync(Comanda.Id);
    }

    static decimal? Ler(string? texto) =>
        decimal.TryParse(texto, NumberStyles.Number, FormatoBrasil.Cultura, out var valor) && valor >= 0 ? valor : null;
}
