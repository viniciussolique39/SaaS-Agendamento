namespace AgendamentoLocal.Instalacao;

/// <summary>Instala ou atualiza: o banco, os logs, os backups e a configuração existentes nunca são apagados.</summary>
public sealed class Instalacao(Argumentos argumentos, Saida saida)
{
    const int TotalEtapas = 7;

    readonly ComandoWindows _comando = new(saida);
    readonly Copiador _copiador = new(saida);

    static string Origem => Path.Combine(AppContext.BaseDirectory, "app");

    public async Task<int> ExecutarAsync()
    {
        var atualizacao = ServicoWindows.Existe();
        saida.Titulo(atualizacao ? "Atualização do Agendamento" : "Instalação do Agendamento");

        if (!Directory.Exists(Path.Combine(Origem, "servidor")))
        {
            saida.Erro($"Pasta 'app\\servidor' não encontrada ao lado do Instalador.exe ({Origem}).");
            return CodigoSaida.ArquivosNaoEncontrados;
        }

        if (!Pergunta.SimOuNao(atualizacao ? "Atualizar agora? O serviço ficará parado por alguns segundos." : "Instalar agora?", true, argumentos.Silencioso))
            return CodigoSaida.Cancelado;

        var servico = new ServicoWindows(_comando);
        Preparar(servico, atualizacao);
        Copiar();

        var config = ConfigServidor.Ler(Locais.ArquivoConfig);
        Registrar(servico, config);

        return await IniciarETestarAsync(servico, config);
    }

    void Preparar(ServicoWindows servico, bool atualizacao)
    {
        saida.Etapa(1, TotalEtapas, atualizacao ? "Parando o serviço atual..." : "Criando as pastas de dados...");
        servico.Parar();

        foreach (var pasta in Locais.PastasDeDados)
            Directory.CreateDirectory(pasta);

        saida.Info($"Dados em {Locais.Dados}");
    }

    void Copiar()
    {
        saida.Etapa(2, TotalEtapas, $"Copiando o servidor para {Locais.Servidor}...");
        _copiador.LimparPasta(Locais.Servidor);
        _copiador.CopiarPasta(Path.Combine(Origem, "servidor"), Locais.Servidor);

        saida.Etapa(3, TotalEtapas, "Configuração...");

        if (File.Exists(Locais.ArquivoConfig))
        {
            saida.Info("Mantendo o appsettings.json atual.");
            return;
        }

        _copiador.CopiarPasta(Path.Combine(Origem, "config"), Locais.Config);
        saida.Info($"Configuração criada em {Locais.ArquivoConfig}");
    }

    void Registrar(ServicoWindows servico, ConfigServidor config)
    {
        saida.Etapa(4, TotalEtapas, $"Registrando o serviço '{Locais.NomeExibicao}' (início automático atrasado, reinício em caso de falha)...");
        servico.Registrar();

        saida.Etapa(5, TotalEtapas, $"Liberando as portas {config.Porta} (TCP) e {config.PortaDescoberta} (UDP) no Firewall do Windows...");
        new Firewall(_comando).Liberar(config.Porta, config.PortaDescoberta);
    }

    async Task<int> IniciarETestarAsync(ServicoWindows servico, ConfigServidor config)
    {
        saida.Etapa(6, TotalEtapas, "Iniciando o serviço...");
        servico.Iniciar();

        saida.Etapa(7, TotalEtapas, $"Testando http://localhost:{config.Porta}/api/sync/ping ...");
        var versao = await TesteServidor.AguardarPingAsync(config.Porta, TimeSpan.FromMinutes(2));

        if (versao is null)
        {
            saida.Erro($"O serviço iniciou, mas não respondeu. Veja os logs em {Locais.Logs}.");
            return CodigoSaida.ServidorNaoRespondeu;
        }

        MostrarEnderecos(config.Porta, versao);
        return CodigoSaida.Sucesso;
    }

    void MostrarEnderecos(int porta, string versao)
    {
        saida.Sucesso($"\nPronto! Agendamento {versao} está rodando como serviço do Windows.");
        saida.Info($"Neste computador: http://localhost:{porta}");

        foreach (var ip in RedeLocal.EnderecosIPv4())
            saida.Sucesso($"      Na rede (celulares e outros PCs): http://{ip}:{porta}");

        saida.Info("Primeiro acesso: usuário 'admin' e senha 'admin' (a troca é obrigatória).");
    }
}
