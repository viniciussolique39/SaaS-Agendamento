using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Mobile.Servicos;
using AgendamentoLocal.Mobile.Sincronizacao;
using AgendamentoLocal.Server.Features.Sync;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Contratos.Clientes;
using AgendamentoLocal.Shared.Contratos.Sync;
using AgendamentoLocal.Shared.Contratos.Usuarios;
using AgendamentoLocal.Tests.Infra;

namespace AgendamentoLocal.Tests.Mobile;

/// <summary>O motor de sincronização do app conversando com o servidor de verdade (em memória).</summary>
public sealed class SincronizacaoAppTests(ApiDeTeste api) : IClassFixture<ApiDeTeste>, IDisposable
{
    const string Url = "http://localhost";

    readonly AppDeTeste _app = new(popular: false);
    readonly CofreEmMemoria _cofre = new();
    readonly EstadoSincronizacao _estado = new();

    [Fact]
    public async Task PareiaRecebeOsCadastrosEnviaOAgendamentoOfflineEReenvioNaoDuplica()
    {
        var cenario = await Cenario.CriarAsync(await api.AdminAsync());
        var (motor, pareamento) = Montar();

        var pareou = await pareamento.ParearAsync(Url, await GerarCodigoAsync(cenario.Api), "Celular da recepção", "Pixel 8");
        var agendamentoId = (await _app.Agendamentos.CriarAsync(new NovoAgendamento(cenario.Cliente.Id, cenario.Profissional.Id, Cenario.Hora(11), [cenario.Servico.Id]))).Valor;

        var enviou = await motor.SincronizarAsync(TestContext.Current.CancellationToken);
        var denovo = await motor.SincronizarAsync(TestContext.Current.CancellationToken);
        var noServidor = await cenario.Api.ObterAsync<AgendamentoDto>($"/api/agendamentos/{agendamentoId}");

        Assert.True(pareou.Sucesso, pareou.Erro?.Mensagem);
        Assert.True(pareou.Valor!.Recebidos > 0);
        Assert.Equal(1 + 1, enviou.Valor!.Enviados);
        Assert.Equal(0, denovo.Valor!.Enviados);
        Assert.Equal("Maria Teste", noServidor.ClienteNome);
        Assert.Equal(StatusSincronizacao.Sincronizado, _app.StatusDe<Agendamento>(agendamentoId));
        Assert.Equal(0, _estado.Pendentes);
        Assert.True(_estado.Online);
    }

    [Fact]
    public async Task AlteracaoFeitaNoPortal_ChegaNoCelular()
    {
        var cenario = await Cenario.CriarAsync(await api.AdminAsync());
        var (motor, pareamento) = Montar();
        await pareamento.ParearAsync(Url, await GerarCodigoAsync(cenario.Api), "Celular", null);

        await cenario.Api.PutAsync($"/api/clientes/{cenario.Cliente.Id}", JsonContent(new SalvarCliente("Maria Atualizada", "67900001111", null, null, null)), TestContext.Current.CancellationToken);
        await motor.SincronizarAsync(TestContext.Current.CancellationToken);

        var local = await new ClientesLocais(_app.Fabrica, _app.Sessao, _app.Relogio).ListarAsync("Atualizada");
        Assert.Equal("67900001111", Assert.Single(local).Telefone);
    }

    [Fact]
    public async Task SemPareamento_NaoTentaSincronizar()
    {
        var (motor, _) = Montar();

        var resultado = await motor.SincronizarAsync(TestContext.Current.CancellationToken);

        Assert.Equal("Pareie o aparelho com o servidor primeiro.", resultado.Erro!.Mensagem);
    }

    [Fact]
    public void QrCodeEEnderecoDigitado_SaoInterpretados()
    {
        var convite = PareamentoApp.LerQrCode("""{"url":"http://192.168.0.10:3030","codigo":"ABCD-2345","serverId":"6f1c7f6e-2b7e-4c55-9a51-8b4a3e6f0c11"}""");

        Assert.Equal("ABCD-2345", convite!.Codigo);
        Assert.Null(PareamentoApp.LerQrCode("isso não é um convite"));
        Assert.Equal("http://192.168.0.10:3030", PareamentoApp.NormalizarEndereco("192.168.0.10"));
        Assert.Equal("http://192.168.0.10:8080", PareamentoApp.NormalizarEndereco("http://192.168.0.10:8080/"));
    }

    [Theory]
    [InlineData("http://192.168.0.10:3030", true)]
    [InlineData("http://10.1.2.3:3030", true)]
    [InlineData("http://172.20.0.5:3030", true)]
    [InlineData("http://barbearia.local:3030", true)]
    [InlineData("http://localhost", true)]
    [InlineData("http://172.32.0.1:3030", false)]
    [InlineData("http://8.8.8.8", false)]
    [InlineData("http://exemplo.com.br", false)]
    public void SoFalaComServidorDaRedeLocal(string url, bool permitido) =>
        Assert.Equal(permitido, AgendamentoLocal.Mobile.Sincronizacao.EnderecoLocal.EhRedeLocal(url));

    (MotorSincronizacao Motor, PareamentoApp Pareamento) Montar()
    {
        var apiServidor = new ApiServidor(new HttpClient(api.Server.CreateHandler()));
        var motor = new MotorSincronizacao(_app.Fabrica, apiServidor, new DescobertaServidor(apiServidor, new SemMulticast()), _cofre, _app.Sessao, _estado, _app.Relogio);

        return (motor, new PareamentoApp(_app.Fabrica, apiServidor, _cofre, _app.Sessao, motor, _estado));
    }

    static async Task<string> GerarCodigoAsync(HttpClient admin)
    {
        var login = $"app{Guid.NewGuid():N}"[..12];
        var usuario = await (await admin.PostarAsync("/api/usuarios", new NovoUsuario("Recepção App", login, "inicial1", PerfilUsuario.Recepcao, null))).LerAsync<UsuarioDto>();

        return (await (await admin.PostarAsync("/api/dispositivos/convite", new NovoConvite(usuario.Id, Url))).LerAsync<ConvitePareamento>()).Codigo;
    }

    static StringContent JsonContent<T>(T dados) =>
        new(System.Text.Json.JsonSerializer.Serialize(dados, ApiDeTeste.Json), System.Text.Encoding.UTF8, "application/json");

    public void Dispose() => _app.Dispose();

    sealed class CofreEmMemoria : ICofre
    {
        readonly Dictionary<string, string> _valores = [];

        public Task<string?> LerAsync(string chave) => Task.FromResult(_valores.GetValueOrDefault(chave));

        public Task GravarAsync(string chave, string valor)
        {
            _valores[chave] = valor;
            return Task.CompletedTask;
        }

        public void Remover(string chave) => _valores.Remove(chave);
    }

    sealed class SemMulticast : IBloqueioMulticast
    {
        public IDisposable Adquirir() => new MemoryStream();
    }
}
