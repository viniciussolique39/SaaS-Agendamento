using AgendamentoLocal.Mobile.Servicos;
using AgendamentoLocal.Mobile.ViewModels.Agenda;
using AgendamentoLocal.Mobile.ViewModels.Infra;
using AgendamentoLocal.Shared.Contratos.Agendamentos;

namespace AgendamentoLocal.Tests.Mobile;

public sealed class ViewModelsTests : IDisposable
{
    readonly AppDeTeste _app = new();
    readonly NavegacaoFalsa _navegacao = new();
    readonly DialogosFalsos _dialogos = new();

    [Fact]
    public async Task Agenda_MostraOsAgendamentosDoDia()
    {
        await _app.Agendamentos.CriarAsync(new NovoAgendamento(_app.Cliente.Id, _app.Profissional.Id, _app.Hora(10), [_app.Servico.Id]));
        var vm = new AgendaViewModel(new AgendaLocal(_app.Fabrica, _app.Sessao), _app.Catalogo, new AgendamentoLocal.Mobile.Sincronizacao.EstadoSincronizacao(), _navegacao);

        await vm.IniciarCommand.ExecuteAsync(null);
        vm.Data = _app.Dia.ToDateTime(TimeOnly.MinValue);
        await vm.CarregarCommand.ExecuteAsync(null);

        var item = Assert.Single(vm.Itens);
        Assert.Equal("Maria", item.Cliente);
        Assert.Equal("10:00 – 10:30", item.Horario);
    }

    [Fact]
    public async Task NovoAgendamento_SemCliente_AvisaEmVezDeSalvar()
    {
        var vm = new NovoAgendamentoViewModel(_app.Catalogo, new ClientesLocais(_app.Fabrica, _app.Sessao, _app.Relogio), _app.Agendamentos, new RecorrenciaLocal(_app.Fabrica, _app.Catalogo, _app.Agendamentos), _navegacao, _dialogos);
        await vm.IniciarCommand.ExecuteAsync(null);

        await vm.SalvarCommand.ExecuteAsync(null);

        Assert.Equal("Escolha o cliente.", _dialogos.Avisos.Single());
        Assert.Equal(0, _navegacao.Voltas);
    }

    public void Dispose() => _app.Dispose();

    sealed class NavegacaoFalsa : INavegacao
    {
        public int Voltas { get; private set; }

        public Task IrParaAsync(string rota, Guid? id = null) => Task.CompletedTask;

        public Task VoltarAsync()
        {
            Voltas++;
            return Task.CompletedTask;
        }
    }

    sealed class DialogosFalsos : IDialogos
    {
        public List<string> Avisos { get; } = [];

        public Task AvisarAsync(string mensagem)
        {
            Avisos.Add(mensagem);
            return Task.CompletedTask;
        }

        public Task<bool> ConfirmarAsync(string titulo, string mensagem) => Task.FromResult(true);

        public Task<string?> PerguntarAsync(string titulo, string mensagem, string? valorInicial = null, bool numerico = false) => Task.FromResult<string?>(null);

        public Task<string?> EscolherAsync(string titulo, IReadOnlyList<string> opcoes) => Task.FromResult<string?>(null);
    }
}
