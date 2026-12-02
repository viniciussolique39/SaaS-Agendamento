namespace AgendamentoLocal.Mobile.ViewModels.Infra;

/// <summary>Abre o "compartilhar" do Android (WhatsApp, e-mail, impressora...) com um arquivo.</summary>
public interface ICompartilhamento
{
    Task CompartilharAsync(string titulo, byte[] conteudo, string nomeArquivo, string tipo);
}
