using System.Collections.ObjectModel;
using System.Globalization;
using AgendamentoLocal.Mobile.Servicos;
using AgendamentoLocal.Mobile.ViewModels.Infra;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Regras;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AgendamentoLocal.Mobile.ViewModels.Agenda;

public sealed partial class DetalhesAgendamentoViewModel(
    AgendaLocal agenda, AgendamentosLocais agendamentos, PagamentosLocais pagamentos, ComandasLocais comandas, ListaEsperaLocal listaEspera,
    CatalogoLocal catalogo, INavegacao navegacao, IDialogos dialogos)
    : ObservableObject
{
    static readonly FormaPagamento[] _formas = Enum.GetValues<FormaPagamento>();

    TimeZoneInfo _fuso = TimeZoneInfo.Utc;

    [ObservableProperty] public partial AgendamentoDto? Agendamento { get; set; }
    [ObservableProperty] public partial string Quando { get; set; } = "";
    [ObservableProperty] public partial string Resumo { get; set; } = "";
    [ObservableProperty] public partial string Status { get; set; } = "";
    [ObservableProperty] public partial string CorStatus { get; set; } = "#F1F5F9";
    [ObservableProperty] public partial bool PodeRemarcar { get; set; }
    [ObservableProperty] public partial bool PodePagar { get; set; }
    [ObservableProperty] public partial DateTime DataRemarcacao { get; set; } = DateTime.Today;

    public ObservableCollection<AcaoStatus> Acoes { get; } = [];
    public ObservableCollection<HorarioLivre> HorariosRemarcacao { get; } = [];

    public async Task CarregarAsync(Guid id)
    {
        _fuso = await catalogo.FusoAsync();
        Agendamento = await agenda.ObterAsync(id);

        if (Agendamento is not { } a)
            return;

        var inicio = TimeZoneInfo.ConvertTimeFromUtc(a.Inicio, _fuso);
        Quando = $"{inicio.ToString("dddd, dd/MM/yyyy", FormatoBrasil.Cultura)} · {inicio:HH:mm} às {TimeZoneInfo.ConvertTimeFromUtc(a.Fim, _fuso):HH:mm}";
        Resumo = $"{string.Join(", ", a.Servicos.Select(s => s.Nome))} com {a.ProfissionalNome} · {FormatoBrasil.Moeda(a.ValorTotal)}";
        Status = RegrasAgendamento.Descrever(a.Status) + (a.EmConflito ? " · CONFLITO DE HORÁRIO" : "");
        CorStatus = CoresStatus.Fundo(a.Status);
        PodeRemarcar = RegrasAgendamento.PodeRemarcar(a.Status);
        PodePagar = RegrasAgendamento.Ativo(a.Status) && a.Status != StatusAgendamento.Concluido;
        DataRemarcacao = inicio.Date;

        Acoes.Clear();
        foreach (var status in RegrasAgendamento.ProximosStatus(a.Status))
            Acoes.Add(new AcaoStatus(status, AcaoStatus.Descrever(status)));
    }

    [RelayCommand]
    async Task MudarStatusAsync(AcaoStatus acao)
    {
        var motivo = acao.Status == StatusAgendamento.Cancelado
            ? await dialogos.PerguntarAsync("Cancelar agendamento", "Motivo do cancelamento")
            : null;

        if (acao.Status == StatusAgendamento.Cancelado && string.IsNullOrWhiteSpace(motivo))
            return;

        var (inicio, fim) = (Agendamento!.Inicio, Agendamento.Fim);
        var resultado = await agendamentos.AlterarStatusAsync(Agendamento.Id, acao.Status, motivo);
        await ConcluirAsync(resultado);

        if (resultado.Sucesso && acao.Status == StatusAgendamento.Cancelado)
            await OferecerListaDeEsperaAsync(inicio, fim);
    }

    [RelayCommand]
    async Task AbrirComandaAsync() => await navegacao.IrParaAsync(Rotas.Comanda, await comandas.AbrirDoAgendamentoAsync(Agendamento!.Id));

    // O horário cancelado ficou livre: oferece na hora quem da lista de espera combina com ele.
    async Task OferecerListaDeEsperaAsync(DateTime inicio, DateTime fim)
    {
        var sugestoes = await listaEspera.SugestoesAsync(Agendamento!.ProfissionalId, inicio, fim);

        if (sugestoes.Count == 0)
            return;

        var escolha = await dialogos.EscolherAsync("Horário liberado! Encaixar da lista de espera?", [.. sugestoes.Select(s => $"{s.ClienteNome} · {s.ServicoNome}")]);

        if (sugestoes.FirstOrDefault(s => escolha == $"{s.ClienteNome} · {s.ServicoNome}") is { } pessoa)
        {
            var encaixe = await listaEspera.EncaixarAsync(pessoa.Id, Agendamento.ProfissionalId, inicio);
            await dialogos.AvisarAsync(encaixe.Sucesso ? $"{pessoa.ClienteNome} encaixado(a)." : encaixe.Erro.Mensagem);
        }
    }

    [RelayCommand]
    async Task PagarAsync()
    {
        var texto = await dialogos.PerguntarAsync("Pagamento", "Valor recebido (R$)", Agendamento!.ValorTotal.ToString("0.00", FormatoBrasil.Cultura), numerico: true);

        if (!decimal.TryParse(texto, NumberStyles.Number, FormatoBrasil.Cultura, out var valor))
            return;

        var forma = await dialogos.EscolherAsync("Forma de pagamento", [.. _formas.Select(FormatoBrasil.Forma)]);

        if (forma is null)
            return;

        await ConcluirAsync(await pagamentos.RegistrarAsync(Agendamento.Id, valor, _formas.First(f => FormatoBrasil.Forma(f) == forma)));
    }

    [RelayCommand]
    async Task BuscarHorariosRemarcacaoAsync()
    {
        HorariosRemarcacao.Clear();
        var livres = await agendamentos.HorariosLivresAsync(Agendamento!.ProfissionalId, [.. Agendamento.Servicos.Select(s => s.ServicoId)], DateOnly.FromDateTime(DataRemarcacao));
        livres.ForEach(h => HorariosRemarcacao.Add(new HorarioLivre(h.Inicio, $"{TimeZoneInfo.ConvertTimeFromUtc(h.Inicio, _fuso):HH:mm}")));

        if (livres.Count == 0)
            await dialogos.AvisarAsync("Nenhum horário livre nesse dia.");
    }

    [RelayCommand]
    async Task RemarcarAsync(HorarioLivre horario)
    {
        if (await dialogos.ConfirmarAsync("Remarcar", $"Remarcar para {DataRemarcacao:dd/MM} às {horario.Texto}?"))
            await ConcluirAsync(await agendamentos.RemarcarAsync(Agendamento!.Id, horario.InicioUtc));
    }

    [RelayCommand]
    Task VerClienteAsync() => navegacao.IrParaAsync(Rotas.HistoricoCliente, Agendamento!.ClienteId);

    async Task ConcluirAsync(Resultado<Guid> resultado)
    {
        if (!resultado.Sucesso)
        {
            await dialogos.AvisarAsync(resultado.Erro.Mensagem);
            return;
        }

        HorariosRemarcacao.Clear();
        await CarregarAsync(Agendamento!.Id);
    }
}
