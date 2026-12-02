using System.Net;
using System.Net.Http.Json;
using AgendamentoLocal.Shared.Contratos.Auth;
using AgendamentoLocal.Shared.Contratos.Usuarios;
using AgendamentoLocal.Tests.Infra;

namespace AgendamentoLocal.Tests.Api;

public sealed class AutenticacaoTests(ApiDeTeste api) : IClassFixture<ApiDeTeste>
{
    [Fact]
    public async Task SemLogin_Retorna401()
    {
        var resposta = await api.NovoCliente().GetAsync("/api/servicos", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task SenhaErrada_RespondeEmPortuguesERegistraFalha()
    {
        var resposta = await api.NovoCliente().PostAsJsonAsync("/api/auth/login", new Login("admin", "errada"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("Usuário ou senha inválidos.", await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task UsuarioNovo_PrecisaTrocarASenhaAntesDeUsar()
    {
        var admin = await api.AdminAsync();
        await (await admin.PostarAsync("/api/usuarios", new NovoUsuario("Recepção", "recepcao1", "inicial1", PerfilUsuario.Recepcao, null))).LerAsync<UsuarioDto>();

        var recepcao = api.NovoCliente();
        await recepcao.PostarAsync("/api/auth/login", new Login("recepcao1", "inicial1"));
        var antes = await recepcao.GetAsync("/api/servicos", TestContext.Current.CancellationToken);

        await recepcao.PostarAsync("/api/auth/trocar-senha", new TrocarSenha("inicial1", "definitiva1"));
        var depois = await recepcao.GetAsync("/api/servicos", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, antes.StatusCode);
        Assert.Equal(HttpStatusCode.OK, depois.StatusCode);
    }

    [Fact]
    public async Task Recepcao_NaoGerenciaUsuarios()
    {
        var admin = await api.AdminAsync();
        await admin.PostarAsync("/api/usuarios", new NovoUsuario("Recepção 2", "recepcao2", "inicial2", PerfilUsuario.Recepcao, null));

        var recepcao = api.NovoCliente();
        await recepcao.PostarAsync("/api/auth/login", new Login("recepcao2", "inicial2"));
        await recepcao.PostarAsync("/api/auth/trocar-senha", new TrocarSenha("inicial2", "definitiva2"));

        Assert.Equal(HttpStatusCode.Forbidden, (await recepcao.GetAsync("/api/usuarios", TestContext.Current.CancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await recepcao.GetAsync("/swagger/index.html", TestContext.Current.CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task Validacao_DevolveMensagensEmPortugues()
    {
        var admin = await api.AdminAsync();

        var resposta = await admin.PostarAsync("/api/servicos", new { nome = "", preco = -1, duracaoMinutos = 1 });
        var corpo = await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("Informe o nome do serviço.", corpo);
        Assert.Contains("Dados inválidos", corpo);
    }
}
