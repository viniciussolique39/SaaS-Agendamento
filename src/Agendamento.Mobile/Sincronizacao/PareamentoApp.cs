using System.Text.Json;
using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Shared.Contratos.Sync;
using AgendamentoLocal.Shared.Sincronizacao;

namespace AgendamentoLocal.Mobile.Sincronizacao;

/// <summary>Primeira conexão: troca o código de uso único (QR Code ou digitado) por um token permanente.</summary>
public sealed class PareamentoApp(FabricaBanco fabrica, ApiServidor api, ICofre cofre, SessaoLocal sessao, MotorSincronizacao motor, EstadoSincronizacao estado)
{
    public static ConvitePareamento? LerQrCode(string conteudo)
    {
        try
        {
            return JsonSerializer.Deserialize<ConvitePareamento>(conteudo, JsonSync.Opcoes);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Endereço digitado à mão: aceita "192.168.0.10", "192.168.0.10:3030" ou a URL completa.</summary>
    public static string NormalizarEndereco(string endereco)
    {
        var limpo = endereco.Trim().TrimEnd('/');
        limpo = limpo.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? limpo : $"http://{limpo}";

        return Uri.TryCreate(limpo, UriKind.Absolute, out var uri) && uri.IsDefaultPort ? $"{uri.Scheme}://{uri.Host}:3030" : limpo;
    }

    public async Task<Resultado<ResumoSincronizacao>> ParearAsync(string url, string codigo, string nomeAparelho, string? modelo)
    {
        var config = await ConfiguracaoSync.LerAsync(fabrica);

        if (await api.PingAsync(url) is not { } ping)
            return Erro.NaoEncontrado($"Servidor não respondeu em {url}. Confira se o celular está no mesmo Wi-Fi.");

        var resposta = await api.ParearAsync(url, new PedidoPareamento(codigo, config.DeviceId, nomeAparelho, modelo));

        if (!resposta.Sucesso)
            return resposta.Erro;

        await SalvarAsync(config, url, ping, resposta.Valor);
        return await motor.SincronizarAsync();
    }

    async Task SalvarAsync(ConfiguracaoSync config, string url, PingResposta ping, RespostaPareamento r)
    {
        // Outro servidor (outro negócio): a cópia local anterior não serve mais.
        var trocouDeServidor = config.ServerId is { } anterior && anterior != r.ServerId;

        if (trocouDeServidor)
            await LimparAsync();

        await cofre.GravarAsync(MotorSincronizacao.ChaveToken, r.Token);
        var nova = config with
        {
            Url = url,
            ServerId = ping.ServerId,
            DispositivoId = r.DispositivoId,
            UsuarioId = r.UsuarioId,
            UsuarioNome = r.UsuarioNome,
            Perfil = r.Perfil,
            ProfissionalId = r.ProfissionalId,
            Negocio = r.Negocio,
            UltimaVersao = trocouDeServidor ? 0 : config.UltimaVersao
        };

        await nova.GravarAsync(fabrica);
        nova.AplicarNa(sessao);
        estado.Pareado = true;
    }

    async Task LimparAsync()
    {
        await using var banco = fabrica.Criar();
        await banco.Database.EnsureDeletedAsync();
        await banco.Database.EnsureCreatedAsync();
    }
}
