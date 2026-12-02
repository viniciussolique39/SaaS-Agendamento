namespace AgendamentoLocal.Mobile.Sincronizacao;

/// <summary>Guarda o token do dispositivo fora do banco (no Android, o SecureStorage criptografado).</summary>
public interface ICofre
{
    Task<string?> LerAsync(string chave);

    Task GravarAsync(string chave, string valor);

    void Remover(string chave);
}
