using CommunityToolkit.Mvvm.ComponentModel;

namespace AgendamentoLocal.Mobile.Sincronizacao;

/// <summary>O que o indicador da tela mostra: online/offline, última sincronização e pendências.</summary>
public sealed partial class EstadoSincronizacao : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Resumo))]
    public partial bool Pareado { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Resumo))]
    public partial bool Online { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Resumo))]
    public partial bool Sincronizando { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Resumo))]
    public partial DateTime? UltimaSincronizacao { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Resumo))]
    public partial int Pendentes { get; set; }

    [ObservableProperty]
    public partial int Conflitos { get; set; }

    [ObservableProperty]
    public partial string? Mensagem { get; set; }

    public string Cor => Online ? "#16A34A" : "#94A3B8";

    public string Resumo => (Pareado, Sincronizando) switch
    {
        (false, _) => "Não pareado com o servidor",
        (_, true) => "Sincronizando...",
        _ => $"{(Online ? "Online" : "Offline")} · {Ultima} · {Pendentes} pendente{(Pendentes == 1 ? "" : "s")}"
    };

    string Ultima => UltimaSincronizacao is { } quando ? $"sincronizado às {quando.ToLocalTime():HH:mm}" : "nunca sincronizado";

    partial void OnOnlineChanged(bool value) => OnPropertyChanged(nameof(Cor));
}
