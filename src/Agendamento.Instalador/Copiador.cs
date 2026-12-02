namespace AgendamentoLocal.Instalacao;

public sealed class Copiador(Saida saida)
{
    const int Tentativas = 10;

    /// <summary>Copia a pasta inteira. Repete se um arquivo ainda estiver preso pelo serviço que acabou de parar.</summary>
    public void CopiarPasta(string origem, string destino)
    {
        foreach (var arquivo in Directory.EnumerateFiles(origem, "*", SearchOption.AllDirectories))
        {
            var alvo = Path.Combine(destino, Path.GetRelativePath(origem, arquivo));
            Directory.CreateDirectory(Path.GetDirectoryName(alvo)!);
            ComRepeticao(() => File.Copy(arquivo, alvo, overwrite: true));
        }
    }

    public void LimparPasta(string pasta)
    {
        if (Directory.Exists(pasta))
            ComRepeticao(() => Directory.Delete(pasta, recursive: true));
    }

    void ComRepeticao(Action acao)
    {
        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                acao();
                return;
            }
            catch (IOException erro) when (tentativa < Tentativas)
            {
                saida.Registrar($"Arquivo em uso, tentando de novo ({tentativa}): {erro.Message}");
                Thread.Sleep(1000);
            }
        }
    }
}
