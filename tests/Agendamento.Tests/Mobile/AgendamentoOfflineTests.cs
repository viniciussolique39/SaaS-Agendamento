using AgendamentoLocal.Mobile.Servicos;
using AgendamentoLocal.Shared.Contratos.Agendamentos;

namespace AgendamentoLocal.Tests.Mobile;

public sealed class AgendamentoOfflineTests : IDisposable
{
    readonly AppDeTeste _app = new();

    [Fact]
    public async Task HorariosLivres_UsamAMesmaRegraDoServidor()
    {
        var livres = await _app.Agendamentos.HorariosLivresAsync(_app.Profissional.Id, [_app.Servico.Id], _app.Dia);

        Assert.Equal(16, livres.Count);
        Assert.DoesNotContain(livres, h => h.Inicio == _app.Hora(12));
    }

    [Fact]
    public async Task ConflitoDeHorario_ERecusadoMesmoOffline()
    {
        Assert.True((await Agendar(10)).Sucesso);

        var conflito = await Agendar(10, 15);

        Assert.Equal(TipoErro.Conflito, conflito.Erro!.Tipo);
    }

    [Fact]
    public async Task ForaDoExpediente_SoComoEncaixe()
    {
        Assert.Equal(TipoErro.Validacao, (await Agendar(19)).Erro!.Tipo);
        Assert.True((await Agendar(19, encaixe: true)).Sucesso);
    }

    [Fact]
    public async Task PagamentoTotal_FechaComandaEConcluiOffline()
    {
        var id = (await Agendar(14)).Valor;
        var pagamentos = new PagamentosLocais(_app.Fabrica, _app.Relogio);

        await pagamentos.RegistrarAsync(id, 50m, FormaPagamento.Pix);
        var agendamento = await new AgendaLocal(_app.Fabrica, _app.Sessao).ObterAsync(id);

        Assert.Equal(StatusAgendamento.Concluido, agendamento!.Status);
    }

    [Fact]
    public async Task CancelarSemMotivo_ERecusado()
    {
        var id = (await Agendar(15)).Valor;

        var resultado = await _app.Agendamentos.AlterarStatusAsync(id, StatusAgendamento.Cancelado);

        Assert.Equal("Informe o motivo do cancelamento.", resultado.Erro!.Mensagem);
    }

    Task<Resultado<Guid>> Agendar(int hora, int minuto = 0, bool encaixe = false) =>
        _app.Agendamentos.CriarAsync(new NovoAgendamento(_app.Cliente.Id, _app.Profissional.Id, _app.Hora(hora, minuto), [_app.Servico.Id], encaixe));

    public void Dispose() => _app.Dispose();
}
