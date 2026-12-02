using AgendamentoLocal.Mobile.Servicos;
using AgendamentoLocal.Mobile.ViewModels.Infra;
using AgendamentoLocal.Shared.Contratos.Clientes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AgendamentoLocal.Mobile.ViewModels.Clientes;

public sealed partial class ClienteFormularioViewModel(ClientesLocais clientes, HistoricoClienteLocal historico, INavegacao navegacao, IDialogos dialogos)
    : ObservableObject
{
    Guid? _id;

    [ObservableProperty] public partial string Titulo { get; set; } = "Novo cliente";
    [ObservableProperty] public partial string Nome { get; set; } = "";
    [ObservableProperty] public partial string? Telefone { get; set; }
    [ObservableProperty] public partial string? Email { get; set; }
    [ObservableProperty] public partial bool TemNascimento { get; set; }
    [ObservableProperty] public partial DateTime Nascimento { get; set; } = new(1990, 1, 1);
    [ObservableProperty] public partial string? Observacoes { get; set; }

    public async Task CarregarAsync(Guid id)
    {
        if ((await historico.ObterAsync(id))?.Cliente is not { } c)
            return;

        _id = id;
        Titulo = "Editar cliente";
        (Nome, Telefone, Email, Observacoes) = (c.Nome, Shared.Comum.Telefone.Formatar(c.Telefone), c.Email, c.Observacoes);
        TemNascimento = c.Nascimento is not null;
        Nascimento = c.Nascimento?.ToDateTime(TimeOnly.MinValue) ?? Nascimento;
    }

    [RelayCommand]
    async Task SalvarAsync()
    {
        var dados = new SalvarCliente(Nome, Telefone, Email, TemNascimento ? DateOnly.FromDateTime(Nascimento) : null, Observacoes);
        var resultado = await clientes.SalvarAsync(_id, dados);

        if (resultado.Sucesso)
            await navegacao.VoltarAsync();
        else
            await dialogos.AvisarAsync(resultado.Erro.Mensagem);
    }
}
