namespace AgendamentoLocal.Instalacao;

/// <summary>Remove serviço, firewall e programa. Os dados (banco, logs, backups) ficam, a menos que se peça o contrário.</summary>
public sealed class Desinstalacao(Argumentos argumentos, Saida saida)
{
    const int TotalEtapas = 4;

    readonly ComandoWindows _comando = new(saida);

    public int Executar()
    {
        saida.Titulo("Desinstalação do Agendamento");

        if (!argumentos.Silencioso && !Pergunta.SimOuNao("Remover o Agendamento deste computador?", false, silencioso: false))
            return CodigoSaida.Cancelado;

        var manterDados = argumentos.Silencioso
            ? !argumentos.RemoverDados
            : Pergunta.SimOuNao("Manter os dados (banco, logs e backups) para uma reinstalação futura?", true, false);

        var config = ConfigServidor.Ler(Locais.ArquivoConfig);
        RemoverServico();
        RemoverFirewall(config);
        RemoverArquivos(manterDados);

        saida.Sucesso("\nAgendamento removido.");
        return CodigoSaida.Sucesso;
    }

    void RemoverServico()
    {
        saida.Etapa(1, TotalEtapas, "Parando e removendo o serviço...");
        new ServicoWindows(_comando).Remover();
    }

    void RemoverFirewall(ConfigServidor config)
    {
        saida.Etapa(2, TotalEtapas, "Removendo as regras do Firewall do Windows...");
        new Firewall(_comando).Remover(config.Porta, config.PortaDescoberta);
    }

    void RemoverArquivos(bool manterDados)
    {
        saida.Etapa(3, TotalEtapas, $"Removendo {Locais.Programa}...");
        ApagarComEspera(Locais.Programa);

        saida.Etapa(4, TotalEtapas, manterDados ? $"Mantendo os dados em {Locais.Dados}." : $"Removendo os dados em {Locais.Dados}...");

        if (!manterDados)
            ApagarComEspera(Locais.Dados);
    }

    // O serviço pode levar alguns segundos para soltar os arquivos depois de parar.
    void ApagarComEspera(string pasta)
    {
        for (var tentativa = 1; Directory.Exists(pasta); tentativa++)
        {
            try
            {
                Directory.Delete(pasta, recursive: true);
            }
            catch (IOException) when (tentativa < 10)
            {
                Thread.Sleep(1000);
            }
        }
    }
}
