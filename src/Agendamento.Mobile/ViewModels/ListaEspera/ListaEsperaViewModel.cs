using System.Collections.ObjectModel;
using AgendamentoLocal.Mobile.Servicos;
using AgendamentoLocal.Mobile.ViewModels.Infra;
using AgendamentoLocal.Shared.Contratos.ListaEspera;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AgendamentoLocal.Mobile.ViewModels.ListaEspera;

public sealed partial class ListaEsperaViewModel(ListaEsperaLocal lista, ClientesLocais clientes, CatalogoLocal catalogo, IDialogos dialogos) : ObservableObject
{
    [ObservableProperty] public partial DateTime Data { get; set; } = DateTime.Today;

    public ObservableCollection<ListaEsperaDto> Pessoas { get; } = [];

    [RelayCommand]
    async Task CarregarAsync()
    {
        var encontrados = await lista.ListarAsync(DateOnly.FromDateTime(Data));
        Pessoas.Clear();
        encontrados.ForEach(Pessoas.Add);
    }

    [RelayCommand]
    async Task AdicionarAsync()
    {
        var busca = await dialogos.PerguntarAsync("Lista de espera", "Nome ou telefone do cliente");
        var encontrados = string.IsNullOrWhiteSpace(busca) ? [] : await clientes.ListarAsync(busca, 10);
        var nomeCliente = encontrados.Count == 0 ? null : await dialogos.EscolherAsync("Cliente", [.. encontrados.Select(c => c.Nome)]);
        var servicos = await catalogo.ServicosAsync();
        var nomeServico = nomeCliente is null ? null : await dialogos.EscolherAsync("Serviço", [.. servicos.Select(s => s.Nome)]);

        if (encontrados.FirstOrDefault(c => c.Nome == nomeCliente) is not { } cliente || servicos.FirstOrDefault(s => s.Nome == nomeServico) is not { } servico)
        {
            await dialogos.AvisarAsync("Escolha um cliente já cadastrado e o serviço.");
            return;
        }

        var faixa = await dialogos.PerguntarAsync("Faixa de horário", "Ex.: 14:00-18:00", "09:00-18:00");

        if (!LerFaixa(faixa, out var de, out var ate))
            return;

        var resultado = await lista.AdicionarAsync(new NovaEspera(cliente.Id, servico.Id, null, DateOnly.FromDateTime(Data), de, ate, null));
        await (resultado.Sucesso ? CarregarAsync() : dialogos.AvisarAsync(resultado.Erro.Mensagem));
    }

    [RelayCommand]
    async Task TirarAsync(ListaEsperaDto pessoa)
    {
        if (await dialogos.ConfirmarAsync("Lista de espera", $"Tirar {pessoa.ClienteNome} da lista?"))
        {
            await lista.CancelarAsync(pessoa.Id);
            await CarregarAsync();
        }
    }

    static bool LerFaixa(string? texto, out TimeOnly de, out TimeOnly ate)
    {
        var partes = (texto ?? "").Split('-', StringSplitOptions.TrimEntries);
        (de, ate) = (default, default);

        return partes.Length == 2 && TimeOnly.TryParse(partes[0], out de) && TimeOnly.TryParse(partes[1], out ate);
    }

    partial void OnDataChanged(DateTime value) => CarregarCommand.Execute(null);
}
