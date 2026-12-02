namespace AgendamentoLocal.Mobile.Sincronizacao;

/// <summary>O Android descarta broadcast UDP recebido se o app não segurar um MulticastLock enquanto escuta.</summary>
public interface IBloqueioMulticast
{
    IDisposable Adquirir();
}
