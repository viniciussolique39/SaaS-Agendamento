using AgendamentoLocal.Mobile.ViewModels.Sincronizacao;
using ZXing.Net.Maui;

namespace AgendamentoLocal.Mobile.Views;

public partial class LeitorQrPage : ContentPage
{
    readonly SincronizacaoViewModel _vm;
    bool _lido;

    public LeitorQrPage(SincronizacaoViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        vm.NomeAparelho = DeviceInfo.Current.Name;
        vm.ModeloAparelho = $"{DeviceInfo.Current.Manufacturer} {DeviceInfo.Current.Model}";
        Leitor.Options = new BarcodeReaderOptions { Formats = BarcodeFormat.QrCode, AutoRotate = true, Multiple = false };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (await Permissions.RequestAsync<Permissions.Camera>() != PermissionStatus.Granted)
        {
            await DisplayAlertAsync("Câmera", "Sem acesso à câmera. Use 'Digitar endereço e código'.", "OK");
            await Shell.Current.GoToAsync("..");
        }
    }

    void AoDetectar(object? remetente, BarcodeDetectionEventArgs evento)
    {
        if (_lido || evento.Results.FirstOrDefault()?.Value is not { } conteudo)
            return;

        _lido = true;
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            Leitor.IsDetecting = false;
            await Shell.Current.GoToAsync("..");
            await _vm.ParearComQrCodeAsync(conteudo);
        });
    }
}
