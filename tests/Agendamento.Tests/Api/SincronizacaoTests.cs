using System.Net;
using System.Net.Http.Json;
using AgendamentoLocal.Server.Features.Sync;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Contratos.Clientes;
using AgendamentoLocal.Shared.Contratos.Sync;
using AgendamentoLocal.Tests.Infra;

namespace AgendamentoLocal.Tests.Api;

public sealed class SincronizacaoTests(ApiDeTeste api) : IClassFixture<ApiDeTeste>
{
    static readonly DateTime _ontem = DateTime.UtcNow.AddDays(-1);

    [Fact]
    public async Task CodigoDePareamento_SoFuncionaUmaVez()
    {
        var admin = await api.AdminAsync();
        var celular = await DispositivoDeTeste.ParearAsync(api, admin);
        var convite = await (await admin.PostarAsync("/api/dispositivos/convite", new NovoConvite(celular.Pareamento.UsuarioId, "http://localhost:3030"))).LerAsync<ConvitePareamento>();
        var pedido = new PedidoPareamento(convite.Codigo, Guid.NewGuid().ToString(), "Outro", null);

        var primeiro = await api.NovoCliente().PostarAsync("/api/sync/parear", pedido);
        var segundo = await api.NovoCliente().PostarAsync("/api/sync/parear", pedido with { DeviceId = Guid.NewGuid().ToString() });

        Assert.Equal(HttpStatusCode.OK, primeiro.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, segundo.StatusCode);
        Assert.NotEmpty(celular.Pareamento.Token);
    }

    [Fact]
    public async Task DispositivoBloqueado_NaoSincronizaMais()
    {
        var admin = await api.AdminAsync();
        var celular = await DispositivoDeTeste.ParearAsync(api, admin);

        await admin.PostAsync($"/api/dispositivos/{celular.Pareamento.DispositivoId}/bloquear", null, TestContext.Current.CancellationToken);
        var resposta = await celular.Http.GetAsync("/api/sync/pull?desde=0", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task ReenviarOMesmoLote_NaoDuplicaNada()
    {
        var cenario = await Cenario.CriarAsync(await api.AdminAsync());
        var celular = await DispositivoDeTeste.ParearAsync(api, cenario.Api);
        var (cliente, agendamento, item) = AgendamentoOffline(cenario, Cenario.Hora(10));
        var lote = Guid.NewGuid();

        var primeiro = await celular.EnviarAsync(lote, cliente, agendamento, item);
        var segundo = await celular.EnviarAsync(lote, cliente, agendamento, item);
        var buscados = await cenario.Api.ObterAsync<List<ClienteDto>>("/api/clientes?busca=Offline");

        Assert.All(primeiro.Itens, i => Assert.Equal(StatusItemSync.Aplicado, i.Status));
        Assert.All(segundo.Itens, i => Assert.Equal(StatusItemSync.Ignorado, i.Status));
        Assert.Single(buscados, c => c.Id == cliente.Id);
        Assert.Equal(agendamento.Id, (await cenario.Api.ObterAsync<AgendamentoDto>($"/api/agendamentos/{agendamento.Id}")).Id);
    }

    [Fact]
    public async Task Pull_TrazSoOQueMudouDepoisDaVersao()
    {
        var admin = await api.AdminAsync();
        var celular = await DispositivoDeTeste.ParearAsync(api, admin);
        var tudo = await PuxarTudoAsync(celular);

        var novo = await (await admin.PostarAsync("/api/clientes", new SalvarCliente("Depois do Pull", null, null, null, null))).LerAsync<ClienteDto>();
        var depois = await celular.PuxarAsync(tudo);

        var registro = Assert.Single(depois.Registros);
        Assert.Equal(novo.Id, registro.Id);
        Assert.Equal(nameof(Cliente), registro.Entidade);
        Assert.False(depois.TemMais);
    }

    [Fact]
    public async Task Pull_PaginaComTemMais()
    {
        var admin = await api.AdminAsync();
        await admin.PostarAsync("/api/clientes", new SalvarCliente("Página 1", null, null, null, null));
        await admin.PostarAsync("/api/clientes", new SalvarCliente("Página 2", null, null, null, null));
        var celular = await DispositivoDeTeste.ParearAsync(api, admin);

        var pagina = await celular.PuxarAsync(0, limite: 1);

        Assert.Single(pagina.Registros);
        Assert.True(pagina.TemMais);
        Assert.Equal(pagina.Registros[0].SyncVersion, pagina.VersaoAtual);
    }

    [Fact]
    public async Task MesmoCampoNosDoisLados_VenceOMaisRecenteEOPerdedorVaiParaAuditoria()
    {
        var admin = await api.AdminAsync();
        var celular = await DispositivoDeTeste.ParearAsync(api, admin);
        var original = await (await admin.PostarAsync("/api/clientes", new SalvarCliente("Conflito Campo", "67911110000", null, null, null))).LerAsync<ClienteDto>();
        await admin.PutAsJsonAsync($"/api/clientes/{original.Id}", new SalvarCliente("Conflito Campo", "67922220000", null, null, null), ApiDeTeste.Json, TestContext.Current.CancellationToken);

        // O app editou o telefone ontem (antes do servidor) e o e-mail também.
        var editadoNoApp = new Cliente { Id = original.Id, Nome = "Conflito Campo", Telefone = "67933330000", Email = "novo@exemplo.com", CreatedAt = _ontem.AddDays(-1) };
        editadoNoApp.VersoesCampos = new() { [nameof(Cliente.Telefone)] = _ontem, [nameof(Cliente.Email)] = _ontem };

        var resposta = await celular.EnviarAsync(Guid.NewGuid(), editadoNoApp);
        var final = await admin.ObterAsync<ClienteDto>($"/api/clientes/{original.Id}");

        Assert.Equal(StatusItemSync.Conflito, resposta.Itens[0].Status);
        Assert.Equal("67922220000", final.Telefone);
        Assert.Equal("novo@exemplo.com", final.Email);
        Assert.Contains(await AuditoriaAsync(original.Id), a => a.Acao == AcaoAuditoria.Conflito && a.Depois!.Contains("67933330000"));
    }

    [Fact]
    public async Task DoisCelularesNoMesmoHorario_AceitaOsDoisEMarcaConflitoAteResolver()
    {
        var cenario = await Cenario.CriarAsync(await api.AdminAsync());
        var (celularA, celularB) = (await DispositivoDeTeste.ParearAsync(api, cenario.Api), await DispositivoDeTeste.ParearAsync(api, cenario.Api));
        var (clienteA, agendamentoA, itemA) = AgendamentoOffline(cenario, Cenario.Hora(15));
        var (clienteB, agendamentoB, itemB) = AgendamentoOffline(cenario, Cenario.Hora(15, 15));

        await celularA.EnviarAsync(Guid.NewGuid(), clienteA, agendamentoA, itemA);
        var segundo = await celularB.EnviarAsync(Guid.NewGuid(), clienteB, agendamentoB, itemB);

        Assert.Equal(StatusItemSync.Conflito, segundo.Itens.Single(i => i.Id == agendamentoB.Id).Status);
        Assert.True((await cenario.Api.ObterAsync<AgendamentoDto>($"/api/agendamentos/{agendamentoA.Id}")).EmConflito);

        await cenario.Api.PatchAsync($"/api/agendamentos/{agendamentoB.Id}/status", new AlterarStatus(StatusAgendamento.Cancelado, "Duplicado"));

        Assert.False((await cenario.Api.ObterAsync<AgendamentoDto>($"/api/agendamentos/{agendamentoA.Id}")).EmConflito);
    }

    [Fact]
    public async Task ExcluidoNoServidorEEditadoNoApp_MantemAExclusao()
    {
        var admin = await api.AdminAsync();
        var celular = await DispositivoDeTeste.ParearAsync(api, admin);
        var cliente = await (await admin.PostarAsync("/api/clientes", new SalvarCliente("Vai Sumir", null, null, null, null))).LerAsync<ClienteDto>();
        await admin.DeleteAsync($"/api/clientes/{cliente.Id}", TestContext.Current.CancellationToken);

        var editado = new Cliente { Id = cliente.Id, Nome = "Editado no App", CreatedAt = _ontem, VersoesCampos = new() { [nameof(Cliente.Nome)] = DateTime.UtcNow } };
        var resposta = await celular.EnviarAsync(Guid.NewGuid(), editado);

        Assert.Equal(StatusItemSync.Conflito, resposta.Itens[0].Status);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/clientes/{cliente.Id}", TestContext.Current.CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task ComandaFechadaOffline_RecebeNumeroDeReciboDoServidor()
    {
        var cenario = await Cenario.CriarAsync(await api.AdminAsync());
        var celular = await DispositivoDeTeste.ParearAsync(api, cenario.Api);
        var comanda = new Comanda { ClienteId = cenario.Cliente.Id, ProfissionalId = cenario.Profissional.Id, Status = StatusComanda.Fechada, Total = 50, CreatedAt = _ontem };
        var item = new ComandaItem { ComandaId = comanda.Id, Tipo = TipoItemComanda.Servico, ItemId = cenario.Servico.Id, Descricao = "Corte", PrecoUnitario = 50, CreatedAt = _ontem };
        var pagamento = new Pagamento { ComandaId = comanda.Id, Valor = 50, Forma = FormaPagamento.Pix, Data = _ontem, CreatedAt = _ontem };

        await celular.EnviarAsync(Guid.NewGuid(), comanda, item, pagamento);
        var noServidor = await cenario.Api.ObterAsync<Shared.Contratos.Comandas.ComandaDto>($"/api/comandas/{comanda.Id}");

        Assert.NotNull(noServidor.ReciboNumero);
    }

    [Fact]
    public async Task Profissional_NaoAlteraCadastroDeServicoPeloApp()
    {
        var cenario = await Cenario.CriarAsync(await api.AdminAsync());
        var celular = await DispositivoDeTeste.ParearAsync(api, cenario.Api, PerfilUsuario.Profissional, cenario.Profissional.Id);

        var resposta = await celular.EnviarAsync(Guid.NewGuid(), new Servico { Nome = "Serviço pirata", Preco = 1, DuracaoMinutos = 10 });

        Assert.Equal(StatusItemSync.Rejeitado, resposta.Itens[0].Status);
    }

    static (Cliente, Agendamento, AgendamentoServico) AgendamentoOffline(Cenario cenario, DateTime inicio)
    {
        var cliente = new Cliente { Nome = $"Offline {Guid.NewGuid():N}"[..14], CreatedAt = _ontem };
        var agendamento = new Agendamento
        {
            ClienteId = cliente.Id,
            ProfissionalId = cenario.Profissional.Id,
            Inicio = inicio,
            Fim = inicio.AddMinutes(30),
            Status = StatusAgendamento.Agendado,
            ValorTotal = 50,
            CreatedAt = _ontem
        };
        var item = new AgendamentoServico { AgendamentoId = agendamento.Id, ServicoId = cenario.Servico.Id, Preco = 50, DuracaoMinutos = 30, CreatedAt = _ontem };

        return (cliente, agendamento, item);
    }

    static async Task<long> PuxarTudoAsync(DispositivoDeTeste celular)
    {
        var (versao, temMais) = (0L, true);

        while (temMais)
            (versao, temMais) = await celular.PuxarAsync(versao) is var r ? (r.VersaoAtual, r.TemMais) : default;

        return versao;
    }

    async Task<List<AuditLog>> AuditoriaAsync(Guid registroId)
    {
        await using var escopo = api.Services.CreateAsyncScope();
        var db = escopo.ServiceProvider.GetRequiredService<AgendamentoDbContext>();

        return await db.AuditLogs.Where(a => a.RegistroId == registroId.ToString()).ToListAsync(TestContext.Current.CancellationToken);
    }
}
