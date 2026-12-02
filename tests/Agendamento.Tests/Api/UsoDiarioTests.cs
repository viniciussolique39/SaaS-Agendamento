using System.Net;
using System.Net.Http.Headers;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Contratos.Auditoria;
using AgendamentoLocal.Shared.Contratos.Clientes;
using AgendamentoLocal.Shared.Contratos.Comandas;
using AgendamentoLocal.Shared.Contratos.Importacao;
using AgendamentoLocal.Shared.Contratos.ListaEspera;
using AgendamentoLocal.Shared.Contratos.Produtos;
using AgendamentoLocal.Shared.Contratos.Recorrencias;
using AgendamentoLocal.Shared.Contratos.Relatorios;
using AgendamentoLocal.Tests.Infra;

namespace AgendamentoLocal.Tests.Api;

public sealed class UsoDiarioTests(ApiDeTeste api) : IClassFixture<ApiDeTeste>
{
    readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Comanda_JuntaServicoEProdutoEFechaComPagamentoDivididoETroco()
    {
        var (cenario, comanda) = await ComandaDoAgendamentoAsync(10);
        var pomada = await (await cenario.Api.PostarAsync("/api/produtos", new SalvarProduto("Pomada", 40m))).LerAsync<ProdutoDto>();

        await (await cenario.Api.PostarAsync($"/api/comandas/{comanda.Id}/itens", new NovoItemComanda(TipoItemComanda.Produto, pomada.Id, 2))).LerAsync<ComandaDto>();
        var faltando = await cenario.Api.PostarAsync($"/api/comandas/{comanda.Id}/fechar", new FecharComanda(10m, [new(50m, FormaPagamento.Pix)]));
        var fechada = await (await cenario.Api.PostarAsync($"/api/comandas/{comanda.Id}/fechar",
            new FecharComanda(10m, [new(100m, FormaPagamento.Pix), new(50m, FormaPagamento.Dinheiro)]))).LerAsync<ComandaDto>();

        Assert.Equal(HttpStatusCode.BadRequest, faltando.StatusCode);
        Assert.Equal(120m, fechada.Total);
        Assert.Equal(StatusComanda.Fechada, fechada.Status);
        Assert.NotNull(fechada.ReciboNumero);
        Assert.Equal(StatusAgendamento.Concluido, (await cenario.Api.ObterAsync<AgendamentoDto>($"/api/agendamentos/{comanda.AgendamentoId}")).Status);
    }

    [Fact]
    public async Task Recibo_TemNumeroSequencialEGeraPdf()
    {
        var (cenario, primeira) = await ComandaDoAgendamentoAsync(11);
        var (_, segunda) = await ComandaDoAgendamentoAsync(13);

        var a = await Fechar(cenario.Api, primeira);
        var b = await Fechar(cenario.Api, segunda);
        var pdf = await cenario.Api.GetAsync($"/api/comandas/{primeira.Id}/recibo.pdf?formato=Termica80mm", _ct);
        var bytes = await pdf.Content.ReadAsByteArrayAsync(_ct);

        Assert.Equal(a.ReciboNumero + 1, b.ReciboNumero);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
    }

    [Fact]
    public async Task Cancelamento_SugereQuemEstaNaListaDeEsperaEEncaixa()
    {
        var cenario = await Cenario.CriarAsync(await api.AdminAsync());
        var agendamento = await (await cenario.AgendarAsync(15)).LerAsync<AgendamentoDto>();
        var outro = await (await cenario.Api.PostarAsync("/api/clientes", new SalvarCliente("Esperando Vaga", null, null, null, null))).LerAsync<ClienteDto>();
        var espera = await (await cenario.Api.PostarAsync("/api/lista-espera",
            new NovaEspera(outro.Id, cenario.Servico.Id, null, Cenario.Dia, new(14, 0), new(17, 0), "Qualquer horário à tarde"))).LerAsync<ListaEsperaDto>();

        await cenario.Api.PatchAsync($"/api/agendamentos/{agendamento.Id}/status", new AlterarStatus(StatusAgendamento.Cancelado, "Imprevisto"));
        var sugestoes = await cenario.Api.ObterAsync<List<ListaEsperaDto>>(
            $"/api/lista-espera/sugestoes?profissionalId={cenario.Profissional.Id}&inicio={agendamento.Inicio:O}&fim={agendamento.Fim:O}");
        var encaixado = await (await cenario.Api.PostarAsync($"/api/lista-espera/{espera.Id}/encaixar", new Encaixar(cenario.Profissional.Id, agendamento.Inicio))).LerAsync<AgendamentoDto>();

        Assert.Contains(sugestoes, s => s.Id == espera.Id);
        Assert.Equal("Esperando Vaga", encaixado.ClienteNome);
        Assert.DoesNotContain(await cenario.Api.ObterAsync<List<ListaEsperaDto>>($"/api/lista-espera?status=Aguardando"), e => e.Id == espera.Id);
    }

    [Fact]
    public async Task Recorrencia_AvisaDataOcupadaEEncerraAsSeguintes()
    {
        var cenario = await Cenario.CriarAsync(await api.AdminAsync());
        var ocupado = Cenario.Dia.AddDays(7);
        await cenario.Api.PostarAsync("/api/agendamentos", new NovoAgendamento(cenario.Cliente.Id, cenario.Profissional.Id, Hora(ocupado, 16), [cenario.Servico.Id]));
        var pedido = new NovaRecorrencia(cenario.Cliente.Id, cenario.Servico.Id, cenario.Profissional.Id, FrequenciaRecorrencia.Semanal, Cenario.Dia, new(16, 0), null, 4);

        var previa = await (await cenario.Api.PostarAsync("/api/recorrencias/verificar", pedido)).LerAsync<ResultadoRecorrencia>();
        var criada = await (await cenario.Api.PostarAsync("/api/recorrencias", pedido)).LerAsync<ResultadoRecorrencia>();
        var encerrar = await cenario.Api.DeleteAsync($"/api/recorrencias/{criada.RecorrenciaId}?aPartirDe={Cenario.Dia.AddDays(14):yyyy-MM-dd}", _ct);
        var situacao = await (await cenario.Api.PostAsync($"/api/recorrencias/{criada.RecorrenciaId}/verificar", null, _ct)).LerAsync<ResultadoRecorrencia>();

        Assert.Equal([ocupado], previa.Ocorrencias.Where(o => !o.Livre).Select(o => o.Data));
        Assert.Equal(3, criada.Ocorrencias.Count(o => o.AgendamentoId is not null));
        Assert.Equal(HttpStatusCode.OK, encerrar.StatusCode);
        Assert.Equal(2, situacao.Ocorrencias.Count(o => !o.Livre && o.Motivo == "Cancelado"));
    }

    [Fact]
    public async Task ImportacaoCsv_PulaDuplicadosEMostraLinhasComErro()
    {
        var admin = await api.AdminAsync();
        await admin.PostarAsync("/api/clientes", new SalvarCliente("Já Existe", "(67) 98765-0000", null, null, null));
        var csv = "Nome;Celular;E-mail;Data de nascimento\n" +
                  "Ana Importada;67911112222;ana@exemplo.com;15/03/1990\n" +
                  "Duplicada no Banco;67 98765-0000;;\n" +
                  ";67900000000;;\n" +
                  "Data Errada;;;31/02/1990\n" +
                  "Ana Repetida;67911112222;;\n";

        var previa = await (await admin.PostAsync("/api/clientes/importar/previa", Arquivo(csv, "clientes.csv"), _ct)).LerAsync<PreviaImportacao>();
        var resultado = await (await admin.PostarAsync("/api/clientes/importar/confirmar", new ConfirmarImportacao(previa.Id, previa.Mapeamento))).LerAsync<ResultadoImportacao>();

        Assert.Equal(1, previa.Mapeamento[CamposImportacao.Telefone]);
        Assert.Equal(3, previa.Mapeamento[CamposImportacao.Nascimento]);
        Assert.Equal(1, resultado.Importadas);
        Assert.Equal(2, resultado.Duplicadas);
        Assert.Equal([4, 5], resultado.Erros.Select(e => e.Linha));
        Assert.Equal(new DateOnly(1990, 3, 15), (await admin.ObterAsync<List<ClienteDto>>("/api/clientes?busca=Ana Importada")).Single().Nascimento);
    }

    [Fact]
    public async Task Relatorios_SomamFaturamentoEComissao()
    {
        var (cenario, comanda) = await ComandaDoAgendamentoAsync(17);
        await Fechar(cenario.Api, comanda);
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);

        var faturamento = await cenario.Api.ObterAsync<RelatorioFaturamento>($"/api/relatorios/faturamento?de={hoje.AddDays(-1):yyyy-MM-dd}&ate={hoje.AddDays(1):yyyy-MM-dd}");
        var profissionais = await cenario.Api.ObterAsync<List<LinhaProfissional>>($"/api/relatorios/profissionais?de={hoje.AddDays(-1):yyyy-MM-dd}&ate={hoje.AddDays(1):yyyy-MM-dd}");

        Assert.True(faturamento.Total >= 50m);
        Assert.Contains(faturamento.PorServico, s => s.Chave == "Corte");
        Assert.Equal(20m, profissionais.Single(p => p.Id == cenario.Profissional.Id).Comissao);
    }

    [Fact]
    public async Task Auditoria_FiltraExportaCsvERestauraDaLixeira()
    {
        var admin = await api.AdminAsync();
        var cliente = await (await admin.PostarAsync("/api/clientes", new SalvarCliente("Para a Lixeira", null, null, null, null))).LerAsync<ClienteDto>();
        await admin.DeleteAsync($"/api/clientes/{cliente.Id}", _ct);

        var pagina = await admin.ObterAsync<PaginaAuditoria>("/api/auditoria?entidade=Cliente&acao=Excluiu");
        var csv = await admin.GetStringAsync("/api/auditoria/csv?entidade=Cliente", _ct);
        var lixeira = await admin.ObterAsync<List<ItemExcluido>>("/api/auditoria/lixeira");
        await admin.PostAsync($"/api/auditoria/lixeira/Cliente/{cliente.Id}/restaurar", null, _ct);

        Assert.Contains(pagina.Itens, a => a.RegistroId == cliente.Id.ToString());
        Assert.StartsWith("﻿DataHoraUtc;Usuario", csv);
        Assert.Contains(lixeira, i => i.Id == cliente.Id && i.Tipo == "Cliente");
        Assert.Equal("Para a Lixeira", (await admin.ObterAsync<ClienteDto>($"/api/clientes/{cliente.Id}")).Nome);
    }

    async Task<(Cenario, ComandaDto)> ComandaDoAgendamentoAsync(int hora)
    {
        var cenario = await Cenario.CriarAsync(await api.AdminAsync());
        var agendamento = await (await cenario.AgendarAsync(hora)).LerAsync<AgendamentoDto>();
        var comanda = await (await cenario.Api.PostarAsync("/api/comandas", new NovaComanda(cenario.Cliente.Id, cenario.Profissional.Id, agendamento.Id))).LerAsync<ComandaDto>();

        return (cenario, comanda);
    }

    static async Task<ComandaDto> Fechar(HttpClient api, ComandaDto comanda) =>
        await (await api.PostarAsync($"/api/comandas/{comanda.Id}/fechar", new FecharComanda(0, [new(comanda.Total, FormaPagamento.Pix)]))).LerAsync<ComandaDto>();

    static DateTime Hora(DateOnly dia, int hora) =>
        TimeZoneInfo.ConvertTimeToUtc(dia.ToDateTime(new TimeOnly(hora, 0)), TimeZoneInfo.FindSystemTimeZoneById("America/Campo_Grande"));

    static MultipartFormDataContent Arquivo(string conteudo, string nome)
    {
        var arquivo = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(conteudo));
        arquivo.Headers.ContentType = new MediaTypeHeaderValue("text/csv");

        return new MultipartFormDataContent { { arquivo, "arquivo", nome } };
    }
}
