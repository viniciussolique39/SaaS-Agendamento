using AgendamentoLocal.Mobile.ViewModels.Infra;

namespace AgendamentoLocal.Mobile.Interface;

public sealed class DialogosShell : IDialogos
{
    static Page Pagina => Shell.Current.CurrentPage;

    public Task AvisarAsync(string mensagem) => Pagina.DisplayAlertAsync("Agendamento", mensagem, "OK");

    public Task<bool> ConfirmarAsync(string titulo, string mensagem) => Pagina.DisplayAlertAsync(titulo, mensagem, "Sim", "Não");

    public Task<string?> PerguntarAsync(string titulo, string mensagem, string? valorInicial = null, bool numerico = false) =>
        Pagina.DisplayPromptAsync(titulo, mensagem, "OK", "Cancelar", initialValue: valorInicial ?? "", keyboard: numerico ? Keyboard.Telephone : Keyboard.Text);

    public async Task<string?> EscolherAsync(string titulo, IReadOnlyList<string> opcoes)
    {
        var escolha = await Pagina.DisplayActionSheetAsync(titulo, "Cancelar", null, [.. opcoes]);

        return opcoes.Contains(escolha) ? escolha : null;
    }
}
