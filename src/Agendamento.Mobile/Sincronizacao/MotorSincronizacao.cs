using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Shared.Contratos.Sync;

namespace AgendamentoLocal.Mobile.Sincronizacao;

/// <summary>Push dos pendentes em lotes, depois pull de tudo que mudou no servidor. Um de cada vez.</summary>
public sealed class MotorSincronizacao(
    FabricaBanco fabrica, ApiServidor api, DescobertaServidor descoberta, ICofre cofre, SessaoLocal sessao, EstadoSincronizacao estado, TimeProvider relogio)
{
    public const string ChaveToken = "token-dispositivo";
    const int TamanhoLote = 100;

    readonly SemaphoreSlim _umPorVez = new(1, 1);

    public async Task<Resultado<ResumoSincronizacao>> SincronizarAsync(CancellationToken parar = default)
    {
        if (!await _umPorVez.WaitAsync(0, parar))
            return Erro.Conflito("Já existe uma sincronização em andamento.");

        try
        {
            estado.Sincronizando = true;
            return await ExecutarAsync(parar);
        }
        catch (Exception erro) when (erro is HttpRequestException or TaskCanceledException or AcessoRevogadoException)
        {
            estado.Online = erro is AcessoRevogadoException;
            return Erro.Validacao(estado.Mensagem = erro is AcessoRevogadoException ? erro.Message : "Não foi possível falar com o servidor.");
        }
        finally
        {
            estado.Sincronizando = false;
            await AtualizarContagemAsync();
            _umPorVez.Release();
        }
    }

    /// <summary>Ao abrir o app: restaura usuário, perfil e status a partir do pareamento salvo.</summary>
    public async Task CarregarAsync()
    {
        var config = await ConfiguracaoSync.LerAsync(fabrica);
        config.AplicarNa(sessao);
        (estado.Pareado, estado.UltimaSincronizacao) = (config.Pareado, config.UltimaSincronizacao);
        await AtualizarContagemAsync();
    }

    public async Task AtualizarContagemAsync()
    {
        await using var banco = fabrica.Criar();
        estado.Pendentes = await Pendencias.ContarAsync(banco, StatusSincronizacao.Pendente);
        estado.Conflitos = await Pendencias.ContarAsync(banco, StatusSincronizacao.Conflito);
    }

    async Task<Resultado<ResumoSincronizacao>> ExecutarAsync(CancellationToken parar)
    {
        var config = await ConfiguracaoSync.LerAsync(fabrica);
        estado.Pareado = config.Pareado;

        if (!config.Pareado || await cofre.LerAsync(ChaveToken) is not { } token)
            return Erro.Validacao(estado.Mensagem = "Pareie o aparelho com o servidor primeiro.");

        var url = await descoberta.LocalizarAsync(config, parar);
        estado.Online = url is not null;

        if (url is null)
            return Erro.NaoEncontrado(estado.Mensagem = "Servidor não encontrado nesta rede. As alterações continuam salvas no aparelho.");

        var (enviados, conflitos) = await EnviarAsync(url, token, parar);
        var (recebidos, versao, intervalo) = await ReceberAsync(url, token, config.UltimaVersao, parar);

        await (config with { Url = url, UltimaVersao = versao, UltimaSincronizacao = relogio.GetUtcNow().UtcDateTime, IntervaloMinutos = intervalo }).GravarAsync(fabrica);
        estado.UltimaSincronizacao = relogio.GetUtcNow().UtcDateTime;
        estado.Mensagem = conflitos > 0 ? $"{conflitos} item(ns) com conflito para a recepção revisar." : null;

        return new ResumoSincronizacao(enviados, recebidos, conflitos);
    }

    async Task<(int Enviados, int Conflitos)> EnviarAsync(string url, string token, CancellationToken parar)
    {
        await using var banco = fabrica.Criar();
        var pendentes = await Pendencias.ListarAsync(banco);
        var conflitos = 0;

        foreach (var lote in pendentes.Chunk(TamanhoLote))
        {
            var resposta = await api.EnviarAsync(url, token, new PedidoPush(Guid.NewGuid(), [.. lote.Select(p => p.Alteracao)]), parar);
            await MarcadorEnviados.MarcarAsync(banco, resposta.Itens, lote.ToDictionary(p => p.Alteracao.Id, p => p.UpdatedAt));
            conflitos += resposta.Itens.Count(i => i.Status is StatusItemSync.Conflito or StatusItemSync.Rejeitado);
        }

        return (pendentes.Count, conflitos);
    }

    async Task<(int Recebidos, long Versao, int Intervalo)> ReceberAsync(string url, string token, long desde, CancellationToken parar)
    {
        var (recebidos, intervalo) = (0, 5);

        while (true)
        {
            var pagina = await api.ReceberAsync(url, token, desde, parar);
            await using var banco = fabrica.Criar();

            recebidos += await AplicadorLocal.AplicarAsync(banco, pagina.Registros);
            await AplicadorLocal.AplicarNegocioAsync(banco, pagina.Negocio);
            (desde, intervalo) = (pagina.VersaoAtual, pagina.Negocio.IntervaloSincronizacaoMinutos);

            if (!pagina.TemMais)
                return (recebidos, desde, intervalo);
        }
    }
}
