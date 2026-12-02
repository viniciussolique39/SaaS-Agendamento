using AgendamentoLocal.Mobile.ViewModels.Infra;

namespace AgendamentoLocal.Mobile.Interface;

public sealed class CompartilhamentoAndroid : ICompartilhamento
{
    public async Task CompartilharAsync(string titulo, byte[] conteudo, string nomeArquivo, string tipo)
    {
        var caminho = Path.Combine(FileSystem.CacheDirectory, nomeArquivo);
        await File.WriteAllBytesAsync(caminho, conteudo);

        await Share.Default.RequestAsync(new ShareFileRequest { Title = titulo, File = new ShareFile(caminho, tipo) });
    }
}
