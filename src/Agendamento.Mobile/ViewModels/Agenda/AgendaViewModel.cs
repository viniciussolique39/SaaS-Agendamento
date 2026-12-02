using System.Collections.ObjectModel;
using AgendamentoLocal.Mobile.Servicos;
using AgendamentoLocal.Mobile.Sincronizacao;
using AgendamentoLocal.Mobile.ViewModels.Infra;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AgendamentoLocal.Mobile.ViewModels.Agenda;

public sealed partial class AgendaViewModel(AgendaLocal agenda, CatalogoLocal catalogo, EstadoSincronizacao estado, INavegacao navegacao) : ObservableObject
{
    public EstadoSincronizacao Sincronizacao => estado;

    TimeZoneInfo _fuso = TimeZoneInfo.Utc;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Titulo))]
    public partial DateTime Data { get; set; } = DateTime.Today;

    [ObservableProperty]
    public partial OpcaoProfissional? Profissional { get; set; }

    [ObservableProperty]
    public partial bool Carregando { get; set; }

    public ObservableCollection<OpcaoProfissional> Profissionais { get; } = [];
    public ObservableCollection<ItemAgenda> Itens { get; } = [];

    public string Titulo => Data.ToString("dddd, dd 'de' MMMM", FormatoBrasil.Cultura);

    public bool Vazio => Itens.Count == 0 && !Carregando;

    [RelayCommand]
    async Task IniciarAsync()
    {
        _fuso = await catalogo.FusoAsync();
        var profissionais = await catalogo.ProfissionaisAsync();

        Profissionais.Clear();
        Profissionais.Add(new OpcaoProfissional(null, "Todos os profissionais"));
        profissionais.ForEach(p => Profissionais.Add(new OpcaoProfissional(p.Id, p.Nome)));
        Profissional ??= Profissionais[0];

        await CarregarAsync();
    }

    [RelayCommand]
    async Task CarregarAsync()
    {
        Carregando = true;
        var inicio = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(Data.Date, DateTimeKind.Unspecified), _fuso);
        var agendamentos = await agenda.ListarAsync(inicio, inicio.AddDays(1), Profissional?.Id);

        Itens.Clear();
        agendamentos.ForEach(a => Itens.Add(ItemAgenda.De(a, _fuso)));
        Carregando = false;
        OnPropertyChanged(nameof(Vazio));
    }

    [RelayCommand]
    void MudarDia(int dias) => Data = Data.AddDays(dias);

    [RelayCommand]
    void Hoje() => Data = DateTime.Today;

    [RelayCommand]
    Task AbrirAsync(ItemAgenda item) => navegacao.IrParaAsync(Rotas.DetalhesAgendamento, item.Id);

    [RelayCommand]
    Task NovoAsync() => navegacao.IrParaAsync(Rotas.NovoAgendamento);

    partial void OnDataChanged(DateTime value) => CarregarCommand.Execute(null);

    partial void OnProfissionalChanged(OpcaoProfissional? value) => CarregarCommand.Execute(null);
}
