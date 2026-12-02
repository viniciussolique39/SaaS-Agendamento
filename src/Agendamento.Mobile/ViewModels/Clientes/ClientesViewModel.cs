using System.Collections.ObjectModel;
using AgendamentoLocal.Mobile.Servicos;
using AgendamentoLocal.Mobile.ViewModels.Infra;
using AgendamentoLocal.Shared.Contratos.Clientes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AgendamentoLocal.Mobile.ViewModels.Clientes;

public sealed partial class ClientesViewModel(ClientesLocais clientes, INavegacao navegacao) : ObservableObject
{
    [ObservableProperty]
    public partial string? Busca { get; set; }

    public ObservableCollection<ClienteDto> Clientes { get; } = [];

    [RelayCommand]
    async Task CarregarAsync()
    {
        var encontrados = await clientes.ListarAsync(Busca);
        Clientes.Clear();
        encontrados.ForEach(Clientes.Add);
    }

    [RelayCommand]
    Task AbrirAsync(ClienteDto cliente) => navegacao.IrParaAsync(Rotas.HistoricoCliente, cliente.Id);

    [RelayCommand]
    Task NovoAsync() => navegacao.IrParaAsync(Rotas.FormularioCliente);

    partial void OnBuscaChanged(string? value) => CarregarCommand.Execute(null);
}
