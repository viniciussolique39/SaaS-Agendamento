using System.Collections.ObjectModel;
using AgendamentoLocal.Mobile.Servicos;
using AgendamentoLocal.Mobile.ViewModels.Infra;
using AgendamentoLocal.Shared.Contratos.Clientes;
using AgendamentoLocal.Shared.Regras;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AgendamentoLocal.Mobile.ViewModels.Clientes;

public sealed partial class HistoricoClienteViewModel(HistoricoClienteLocal historico, ClientesLocais clientes, CatalogoLocal catalogo, INavegacao navegacao, IDialogos dialogos)
    : ObservableObject
{
    Guid _id;

    [ObservableProperty] public partial ClienteDto? Cliente { get; set; }
    [ObservableProperty] public partial string Contato { get; set; } = "";
    [ObservableProperty] public partial string Indicadores { get; set; } = "";
    [ObservableProperty] public partial string Preferencias { get; set; } = "";
    [ObservableProperty] public partial string? NovaObservacao { get; set; }

    public ObservableCollection<VisitaItem> Visitas { get; } = [];
    public ObservableCollection<string> Observacoes { get; } = [];

    public async Task CarregarAsync(Guid id)
    {
        _id = id;
        var fuso = await catalogo.FusoAsync();

        if (await historico.ObterAsync(id) is not { } h)
            return;

        Cliente = h.Cliente;
        Contato = string.Join(" · ", new[] { Telefone.Formatar(h.Cliente.Telefone), h.Cliente.Email }.Where(t => !string.IsNullOrEmpty(t)));
        Indicadores = Resumir(h.Indicadores, fuso);
        Preferencias = h.Indicadores.ServicosPreferidos.Count == 0 ? "" : $"Prefere {string.Join(", ", h.Indicadores.ServicosPreferidos)} com {string.Join(", ", h.Indicadores.ProfissionaisPreferidos)}.";

        Visitas.Clear();
        h.Visitas.ForEach(v => Visitas.Add(VisitaItem.De(v, fuso)));
        Observacoes.Clear();
        h.Observacoes.ForEach(o => Observacoes.Add($"{TimeZoneInfo.ConvertTimeFromUtc(o.Data, fuso):dd/MM/yyyy} · {o.Texto}"));
    }

    [RelayCommand]
    async Task AdicionarObservacaoAsync()
    {
        var resultado = await clientes.AdicionarObservacaoAsync(_id, NovaObservacao ?? "");

        if (!resultado.Sucesso)
        {
            await dialogos.AvisarAsync(resultado.Erro.Mensagem);
            return;
        }

        NovaObservacao = null;
        await CarregarAsync(_id);
    }

    [RelayCommand]
    Task EditarAsync() => navegacao.IrParaAsync(Rotas.FormularioCliente, _id);

    static string Resumir(IndicadoresCliente i, TimeZoneInfo fuso) =>
        $"{i.Visitas} visitas · gastou {FormatoBrasil.Moeda(i.TotalGasto)} · ticket {FormatoBrasil.Moeda(i.TicketMedio)}\n" +
        $"Última visita: {(i.UltimaVisita is { } u ? TimeZoneInfo.ConvertTimeFromUtc(u, fuso).ToString("dd/MM/yyyy") : "—")}" +
        $"{(i.FrequenciaMediaDias is { } f ? $" · volta a cada {f:0} dias" : "")} · {i.Faltas} faltas · {i.Cancelamentos} cancelamentos";
}
