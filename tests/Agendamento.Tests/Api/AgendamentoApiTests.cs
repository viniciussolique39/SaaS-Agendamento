using System.Net;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Contratos.Auth;
using AgendamentoLocal.Shared.Contratos.Clientes;
using AgendamentoLocal.Shared.Contratos.Disponibilidade;
using AgendamentoLocal.Shared.Contratos.Usuarios;
using AgendamentoLocal.Tests.Infra;

namespace AgendamentoLocal.Tests.Api;

public sealed class AgendamentoApiTests(ApiDeTeste api) : IClassFixture<ApiDeTeste>
{
    [Fact]
    public async Task MesmoHorarioMesmoProfissional_ERecusado()
    {
        var cenario = await NovoCenarioAsync();
        await (await cenario.AgendarAsync(10)).LerAsync<AgendamentoDto>();

        var conflito = await cenario.AgendarAsync(10, 15);

        Assert.Equal(HttpStatusCode.Conflict, conflito.StatusCode);
        Assert.Contains("já tem um agendamento", await conflito.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ForaDoExpediente_SoEntraComoEncaixe()
    {
        var cenario = await NovoCenarioAsync();

        var almoco = await cenario.AgendarAsync(12, 15);
        var encaixe = await (await cenario.AgendarAsync(12, 15, encaixe: true)).LerAsync<AgendamentoDto>();

        Assert.Equal(HttpStatusCode.BadRequest, almoco.StatusCode);
        Assert.True(encaixe.Encaixe);
    }

    [Fact]
    public async Task EncaixeSobreOutroAgendamento_TambemERecusado()
    {
        var cenario = await NovoCenarioAsync();
        await (await cenario.AgendarAsync(15)).LerAsync<AgendamentoDto>();

        Assert.Equal(HttpStatusCode.Conflict, (await cenario.AgendarAsync(15, 10, encaixe: true)).StatusCode);
    }

    [Fact]
    public async Task Disponibilidade_TiraOHorarioOcupadoEOAlmoco()
    {
        var cenario = await NovoCenarioAsync();
        await (await cenario.AgendarAsync(9)).LerAsync<AgendamentoDto>();

        var livres = await LivresAsync(cenario);

        Assert.DoesNotContain(livres, h => h.Inicio == Cenario.Hora(9));
        Assert.DoesNotContain(livres, h => h.Inicio == Cenario.Hora(12));
        Assert.Contains(livres, h => h.Inicio == Cenario.Hora(9, 30));
        Assert.Equal(15, livres.Count);
    }

    [Fact]
    public async Task Cancelar_ExigeMotivoELiberaOHorario()
    {
        var cenario = await NovoCenarioAsync();
        var agendamento = await (await cenario.AgendarAsync(11)).LerAsync<AgendamentoDto>();

        var semMotivo = await cenario.Api.PatchAsync($"/api/agendamentos/{agendamento.Id}/status", new AlterarStatus(StatusAgendamento.Cancelado));
        var cancelado = await (await cenario.Api.PatchAsync($"/api/agendamentos/{agendamento.Id}/status",
            new AlterarStatus(StatusAgendamento.Cancelado, "Cliente pediu"))).LerAsync<AgendamentoDto>();

        Assert.Equal(HttpStatusCode.BadRequest, semMotivo.StatusCode);
        Assert.Equal("Cliente pediu", cancelado.MotivoCancelamento);
        Assert.Contains(await LivresAsync(cenario), h => h.Inicio == Cenario.Hora(11));
    }

    [Fact]
    public async Task Remarcar_ApareceNaTrilhaDoAgendamento()
    {
        var cenario = await NovoCenarioAsync();
        var agendamento = await (await cenario.AgendarAsync(14)).LerAsync<AgendamentoDto>();

        var remarcado = await (await cenario.Api.PostarAsync($"/api/agendamentos/{agendamento.Id}/remarcar",
            new Remarcar(Cenario.Hora(16)))).LerAsync<AgendamentoDto>();
        var trilha = await cenario.Api.ObterAsync<List<EventoAgendamento>>($"/api/agendamentos/{agendamento.Id}/historico");

        Assert.Equal(Cenario.Hora(16, 30), remarcado.Fim);
        Assert.Equal("Agendamento criado", trilha[0].Descricao);
        Assert.Contains(trilha, e => e.Descricao.StartsWith("Remarcado de") && e.Descricao.EndsWith("16:00"));
    }

    [Fact]
    public async Task PagamentoTotal_FechaAComandaEConcluiOAtendimento()
    {
        var cenario = await NovoCenarioAsync();
        var agendamento = await (await cenario.AgendarAsync(17)).LerAsync<AgendamentoDto>();

        await (await cenario.Api.PostarAsync($"/api/agendamentos/{agendamento.Id}/pagamentos", new RegistrarPagamento(20m, FormaPagamento.Dinheiro))).LerAsync<AgendamentoDto>();
        var pago = await (await cenario.Api.PostarAsync($"/api/agendamentos/{agendamento.Id}/pagamentos", new RegistrarPagamento(30m, FormaPagamento.Pix))).LerAsync<AgendamentoDto>();
        var trilha = await cenario.Api.ObterAsync<List<EventoAgendamento>>($"/api/agendamentos/{agendamento.Id}/historico");

        Assert.Equal(StatusAgendamento.Concluido, pago.Status);
        Assert.Contains(trilha, e => e.Descricao.Contains("Pix"));
    }

    [Fact]
    public async Task HistoricoDoCliente_SomaVisitasEMostraAlteracaoDeTelefone()
    {
        var cenario = await NovoCenarioAsync();
        var agendamento = await (await cenario.AgendarAsync(10)).LerAsync<AgendamentoDto>();
        await cenario.Api.PostarAsync($"/api/agendamentos/{agendamento.Id}/pagamentos", new RegistrarPagamento(50m, FormaPagamento.CartaoCredito));
        await cenario.Api.PutAsync($"/api/clientes/{cenario.Cliente.Id}", Json(new SalvarCliente("Maria Teste", "67911112222", null, null, null)), TestContext.Current.CancellationToken);

        var historico = await cenario.Api.ObterAsync<HistoricoCliente>($"/api/clientes/{cenario.Cliente.Id}/historico");

        Assert.Equal(1, historico.Indicadores.Visitas);
        Assert.Equal(50m, historico.Indicadores.TotalGasto);
        Assert.Equal(["Corte"], historico.Indicadores.ServicosPreferidos);
        Assert.Contains(historico.Alteracoes, a => a is { Campo: "Telefone", Antes: "67988887777", Depois: "67911112222" });
    }

    [Fact]
    public async Task BuscaDeCliente_AceitaTelefoneComMascara()
    {
        var cenario = await NovoCenarioAsync();

        var encontrados = await cenario.Api.ObterAsync<List<ClienteDto>>("/api/clientes?busca=98888-7777");

        Assert.Contains(encontrados, c => c.Id == cenario.Cliente.Id);
    }

    [Fact]
    public async Task Profissional_SoVeEMexeNaPropriaAgenda()
    {
        var meu = await NovoCenarioAsync();
        var outro = await Cenario.CriarAsync(meu.Api);
        var agendamentoDoOutro = await (await outro.AgendarAsync(10)).LerAsync<AgendamentoDto>();
        await (await meu.AgendarAsync(10)).LerAsync<AgendamentoDto>();

        var profissional = await LogarComoProfissionalAsync(meu);
        var agenda = await profissional.ObterAsync<List<AgendamentoDto>>($"/api/agendamentos?de={Cenario.Hora(0):O}&ate={Cenario.Hora(23):O}");
        var mexerNoOutro = await profissional.PatchAsync($"/api/agendamentos/{agendamentoDoOutro.Id}/status", new AlterarStatus(StatusAgendamento.Confirmado));

        Assert.All(agenda, a => Assert.Equal(meu.Profissional.Id, a.ProfissionalId));
        Assert.NotEmpty(agenda);
        Assert.Equal(HttpStatusCode.Forbidden, mexerNoOutro.StatusCode);
    }

    async Task<Cenario> NovoCenarioAsync() => await Cenario.CriarAsync(await api.AdminAsync());

    static Task<List<HorarioLivreDto>> LivresAsync(Cenario cenario) =>
        cenario.Api.ObterAsync<List<HorarioLivreDto>>(
            $"/api/disponibilidade?profissionalId={cenario.Profissional.Id}&servicoIds={cenario.Servico.Id}&data={Cenario.Dia:yyyy-MM-dd}");

    async Task<HttpClient> LogarComoProfissionalAsync(Cenario cenario)
    {
        var login = $"prof{Guid.NewGuid():N}"[..12];
        await (await cenario.Api.PostarAsync("/api/usuarios",
            new NovoUsuario("Profissional", login, "inicial1", PerfilUsuario.Profissional, cenario.Profissional.Id))).LerAsync<UsuarioDto>();

        var cliente = api.NovoCliente();
        await cliente.PostarAsync("/api/auth/login", new Login(login, "inicial1"));
        await cliente.PostarAsync("/api/auth/trocar-senha", new TrocarSenha("inicial1", "definitiva1"));

        return cliente;
    }

    static StringContent Json<T>(T dados) =>
        new(System.Text.Json.JsonSerializer.Serialize(dados, ApiDeTeste.Json), System.Text.Encoding.UTF8, "application/json");
}
