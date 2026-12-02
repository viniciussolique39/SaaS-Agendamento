using System.Collections.ObjectModel;
using System.ComponentModel;
using AgendamentoLocal.Mobile.Servicos;
using AgendamentoLocal.Mobile.ViewModels.Infra;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Contratos.Clientes;
using AgendamentoLocal.Shared.Contratos.Profissionais;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AgendamentoLocal.Mobile.ViewModels.Agenda;

public sealed partial class NovoAgendamentoViewModel(
    CatalogoLocal catalogo, ClientesLocais clientes, AgendamentosLocais agendamentos, RecorrenciaLocal recorrencias, INavegacao navegacao, IDialogos dialogos) : ObservableObject
{
    TimeZoneInfo _fuso = TimeZoneInfo.Utc;
    List<ProfissionalDto> _profissionais = [];

    [ObservableProperty] public partial string? Busca { get; set; }
    [ObservableProperty] public partial ClienteDto? Cliente { get; set; }
    [ObservableProperty] public partial OpcaoProfissional? Profissional { get; set; }
    [ObservableProperty] public partial DateTime Data { get; set; } = DateTime.Today;
    [ObservableProperty] public partial HorarioLivre? Horario { get; set; }
    [ObservableProperty] public partial bool Encaixe { get; set; }
    [ObservableProperty] public partial TimeSpan HoraEncaixe { get; set; } = new(9, 0, 0);
    [ObservableProperty] public partial string Total { get; set; } = "";
    [ObservableProperty] public partial bool Repetir { get; set; }
    [ObservableProperty] public partial string Frequencia { get; set; } = "Toda semana";
    [ObservableProperty] public partial int Vezes { get; set; } = 8;

    public List<string> Frequencias { get; } = ["Toda semana", "A cada 15 dias", "Todo mês"];

    public ObservableCollection<ClienteDto> ClientesEncontrados { get; } = [];
    public ObservableCollection<OpcaoProfissional> Profissionais { get; } = [];
    public ObservableCollection<ServicoEscolhido> Servicos { get; } = [];
    public ObservableCollection<HorarioLivre> Horarios { get; } = [];

    IEnumerable<ServicoEscolhido> Escolhidos => Servicos.Where(s => s.Selecionado);

    [RelayCommand]
    async Task IniciarAsync()
    {
        _fuso = await catalogo.FusoAsync();
        _profissionais = await catalogo.ProfissionaisAsync();
        Profissionais.Clear();
        _profissionais.ForEach(p => Profissionais.Add(new OpcaoProfissional(p.Id, p.Nome)));
        Profissional = Profissionais.FirstOrDefault();
    }

    [RelayCommand]
    void EscolherCliente(ClienteDto cliente)
    {
        Cliente = cliente;
        ClientesEncontrados.Clear();
    }

    [RelayCommand]
    async Task CadastrarClienteAsync()
    {
        var nome = await dialogos.PerguntarAsync("Novo cliente", "Nome do cliente", Busca);

        if (string.IsNullOrWhiteSpace(nome))
            return;

        var telefone = await dialogos.PerguntarAsync("Novo cliente", "Telefone / WhatsApp (opcional)", numerico: true);
        var resultado = await clientes.SalvarAsync(null, new SalvarCliente(nome, telefone, null, null, null));

        if (resultado.Sucesso)
            EscolherCliente(resultado.Valor);
        else
            await dialogos.AvisarAsync(resultado.Erro.Mensagem);
    }

    [RelayCommand]
    async Task SalvarAsync()
    {
        if (Pendencia() is { } pendencia)
        {
            await dialogos.AvisarAsync(pendencia);
            return;
        }

        var inicio = Encaixe
            ? TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(Data.Date + HoraEncaixe, DateTimeKind.Unspecified), _fuso)
            : Horario!.InicioUtc;

        if (Repetir)
        {
            await CriarRecorrenciaAsync(inicio);
            return;
        }

        var resultado = await agendamentos.CriarAsync(new NovoAgendamento(Cliente!.Id, Profissional!.Id!.Value, inicio, [.. Escolhidos.Select(s => s.Servico.Id)], Encaixe));

        if (resultado.Sucesso)
            await navegacao.VoltarAsync();
        else
            await dialogos.AvisarAsync(resultado.Erro.Mensagem);
    }

    // Cliente fixo: mesma regra de datas do servidor; as ocupadas ficam de fora e são avisadas.
    async Task CriarRecorrenciaAsync(DateTime inicioUtc)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(inicioUtc, _fuso);
        var frequencia = Frequencias.IndexOf(Frequencia) switch { 1 => FrequenciaRecorrencia.Quinzenal, 2 => FrequenciaRecorrencia.Mensal, _ => FrequenciaRecorrencia.Semanal };
        var resultado = await recorrencias.CriarAsync(new Shared.Contratos.Recorrencias.NovaRecorrencia(
            Cliente!.Id, Escolhidos.First().Servico.Id, Profissional!.Id!.Value, frequencia, DateOnly.FromDateTime(local), TimeOnly.FromDateTime(local), null, Vezes));

        if (!resultado.Sucesso)
        {
            await dialogos.AvisarAsync(resultado.Erro.Mensagem);
            return;
        }

        var ocupadas = resultado.Valor.Ocorrencias.Where(o => !o.Livre).Select(o => o.Data.ToString("dd/MM")).ToList();
        await dialogos.AvisarAsync($"{resultado.Valor.Agendadas} agendamento(s) criados.{(ocupadas.Count > 0 ? $" Ocupadas: {string.Join(", ", ocupadas)}." : "")}");
        await navegacao.VoltarAsync();
    }

    string? Pendencia() => (Cliente, Profissional, Escolhidos.Any(), Encaixe, Horario) switch
    {
        (null, _, _, _, _) => "Escolha o cliente.",
        (_, null, _, _, _) => "Escolha o profissional.",
        (_, _, false, _, _) => "Escolha pelo menos um serviço.",
        (_, _, _, false, null) => "Escolha um horário livre ou marque como encaixe.",
        _ => null
    };

    async Task CarregarHorariosAsync()
    {
        Horario = null;
        Horarios.Clear();
        Total = Escolhidos.Any() ? $"Total {FormatoBrasil.Moeda(Escolhidos.Sum(s => s.Servico.Preco))} · {Escolhidos.Sum(s => s.Servico.DuracaoMinutos)} min" : "";

        if (Profissional?.Id is not { } id || !Escolhidos.Any())
            return;

        var livres = await agendamentos.HorariosLivresAsync(id, [.. Escolhidos.Select(s => s.Servico.Id)], DateOnly.FromDateTime(Data));
        livres.ForEach(h => Horarios.Add(new HorarioLivre(h.Inicio, $"{TimeZoneInfo.ConvertTimeFromUtc(h.Inicio, _fuso):HH:mm}")));
    }

    async Task AtualizarServicosAsync()
    {
        var feitos = _profissionais.FirstOrDefault(p => p.Id == Profissional?.Id)?.ServicoIds ?? [];
        var todos = await catalogo.ServicosAsync();

        foreach (var servico in Servicos)
            servico.PropertyChanged -= AoEscolherServico;

        Servicos.Clear();

        foreach (var servico in todos.Where(s => feitos.Contains(s.Id)).Select(s => new ServicoEscolhido(s)))
        {
            servico.PropertyChanged += AoEscolherServico;
            Servicos.Add(servico);
        }

        await CarregarHorariosAsync();
    }

    async void AoEscolherServico(object? remetente, PropertyChangedEventArgs evento) => await CarregarHorariosAsync();

    async partial void OnBuscaChanged(string? value)
    {
        ClientesEncontrados.Clear();

        if (string.IsNullOrWhiteSpace(value) || value.Length < 2)
            return;

        (await clientes.ListarAsync(value, 8)).ForEach(ClientesEncontrados.Add);
    }

    async partial void OnProfissionalChanged(OpcaoProfissional? value) => await AtualizarServicosAsync();

    async partial void OnDataChanged(DateTime value) => await CarregarHorariosAsync();
}
