using AgendamentoLocal.Mobile.Servicos;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Contratos.ListaEspera;
using AgendamentoLocal.Shared.Contratos.Recorrencias;
using AgendamentoLocal.Shared.Recibos;

namespace AgendamentoLocal.Tests.Mobile;

public sealed class UsoDiarioOfflineTests : IDisposable
{
    readonly AppDeTeste _app = new();

    ComandasLocais Comandas => new(_app.Fabrica, _app.Catalogo, _app.Relogio);
    ListaEsperaLocal Espera => new(_app.Fabrica, _app.Catalogo, _app.Agendamentos);

    [Fact]
    public async Task ComandaOffline_FechaComPagamentoDivididoEGeraReciboProvisorio()
    {
        var agendamentoId = (await _app.Agendamentos.CriarAsync(new NovoAgendamento(_app.Cliente.Id, _app.Profissional.Id, _app.Hora(10), [_app.Servico.Id]))).Valor;
        var comandaId = await Comandas.AbrirDoAgendamentoAsync(agendamentoId);

        var faltando = await Comandas.FecharAsync(comandaId, 0, [(20m, FormaPagamento.Pix)]);
        var fechou = await Comandas.FecharAsync(comandaId, 5m, [(20m, FormaPagamento.Pix), (30m, FormaPagamento.Dinheiro)]);
        var pdf = await Comandas.ReciboAsync(comandaId, FormatoRecibo.A4);
        var agendamento = await new AgendaLocal(_app.Fabrica, _app.Sessao).ObterAsync(agendamentoId);

        Assert.False(faltando.Sucesso);
        Assert.True(fechou.Sucesso);
        Assert.Equal(StatusAgendamento.Concluido, agendamento!.Status);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf!, 0, 4));
        Assert.Contains("PROVIS", System.Text.Encoding.Latin1.GetString(pdf!));
    }

    [Fact]
    public async Task CancelarOffline_SugereEEncaixaQuemEstaNaLista()
    {
        var agendamentoId = (await _app.Agendamentos.CriarAsync(new NovoAgendamento(_app.Cliente.Id, _app.Profissional.Id, _app.Hora(15), [_app.Servico.Id]))).Valor;
        var esperaId = (await Espera.AdicionarAsync(new NovaEspera(_app.Cliente.Id, _app.Servico.Id, null, _app.Dia, new(14, 0), new(18, 0), null))).Valor;
        await _app.Agendamentos.AlterarStatusAsync(agendamentoId, StatusAgendamento.Cancelado, "Desistiu");

        var sugestoes = await Espera.SugestoesAsync(_app.Profissional.Id, _app.Hora(15), _app.Hora(15, 30));
        var encaixe = await Espera.EncaixarAsync(esperaId, _app.Profissional.Id, _app.Hora(15));

        Assert.Equal(esperaId, Assert.Single(sugestoes).Id);
        Assert.True(encaixe.Sucesso);
        Assert.Empty(await Espera.ListarAsync(_app.Dia));
    }

    [Fact]
    public async Task RecorrenciaOffline_PulaDataOcupada()
    {
        await _app.Agendamentos.CriarAsync(new NovoAgendamento(_app.Cliente.Id, _app.Profissional.Id, _app.Hora(9).AddDays(14), [_app.Servico.Id]));

        var resultado = await new RecorrenciaLocal(_app.Fabrica, _app.Catalogo, _app.Agendamentos).CriarAsync(
            new NovaRecorrencia(_app.Cliente.Id, _app.Servico.Id, _app.Profissional.Id, FrequenciaRecorrencia.Semanal, _app.Dia, new(9, 0), null, 4));

        Assert.Equal(3, resultado.Valor!.Agendadas);
        Assert.Equal([_app.Dia.AddDays(14)], resultado.Valor.Ocorrencias.Where(o => !o.Livre).Select(o => o.Data));
    }

    public void Dispose() => _app.Dispose();
}
