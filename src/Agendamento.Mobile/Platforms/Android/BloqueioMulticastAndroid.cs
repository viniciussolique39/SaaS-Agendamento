using AgendamentoLocal.Mobile.Sincronizacao;
using Android.Content;
using Android.Net.Wifi;

namespace AgendamentoLocal.Mobile;

public sealed class BloqueioMulticastAndroid : IBloqueioMulticast
{
    public IDisposable Adquirir()
    {
        var wifi = (WifiManager?)Android.App.Application.Context.GetSystemService(Context.WifiService);
        var bloqueio = wifi?.CreateMulticastLock("agendamento-descoberta");
        bloqueio?.SetReferenceCounted(false);
        bloqueio?.Acquire();

        return new Liberar(bloqueio);
    }

    sealed class Liberar(WifiManager.MulticastLock? bloqueio) : IDisposable
    {
        public void Dispose() => bloqueio?.Release();
    }
}
