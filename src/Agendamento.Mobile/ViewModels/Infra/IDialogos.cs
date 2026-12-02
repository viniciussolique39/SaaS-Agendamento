namespace AgendamentoLocal.Mobile.ViewModels.Infra;

public interface IDialogos
{
    Task AvisarAsync(string mensagem);

    Task<bool> ConfirmarAsync(string titulo, string mensagem);

    Task<string?> PerguntarAsync(string titulo, string mensagem, string? valorInicial = null, bool numerico = false);

    Task<string?> EscolherAsync(string titulo, IReadOnlyList<string> opcoes);
}
