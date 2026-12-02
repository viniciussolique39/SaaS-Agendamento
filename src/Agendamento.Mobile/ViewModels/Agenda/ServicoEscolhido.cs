using AgendamentoLocal.Shared.Contratos.Servicos;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AgendamentoLocal.Mobile.ViewModels.Agenda;

public sealed partial class ServicoEscolhido(ServicoDto servico) : ObservableObject
{
    public ServicoDto Servico { get; } = servico;

    public string Descricao => $"{Servico.Nome} · {Servico.DuracaoMinutos} min · {FormatoBrasil.Moeda(Servico.Preco)}";

    [ObservableProperty]
    public partial bool Selecionado { get; set; }
}
