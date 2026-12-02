using AgendamentoLocal.Mobile.Dados;

namespace AgendamentoLocal.Tests.Mobile;

public sealed class GravacaoOfflineTests : IDisposable
{
    readonly AppDeTeste _app = new();
    readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public void DadosVindosDoServidor_FicamSincronizados() =>
        Assert.Equal(StatusSincronizacao.Sincronizado, _app.StatusDe<Cliente>(_app.Cliente.Id));

    [Fact]
    public async Task CriarOffline_FicaPendenteComDispositivoDeOrigem()
    {
        var cliente = new Cliente { Nome = "Novo offline" };

        await using (var banco = _app.Fabrica.Criar())
        {
            banco.Clientes.Add(cliente);
            await banco.SaveChangesAsync(_ct);
        }

        await using var leitura = _app.Fabrica.Criar();
        var salvo = await leitura.Clientes.SingleAsync(c => c.Id == cliente.Id, _ct);

        Assert.Equal(StatusSincronizacao.Pendente, _app.StatusDe<Cliente>(cliente.Id));
        Assert.Equal(_app.Sessao.DispositivoId, salvo.OriginDeviceId);
        Assert.Equal(_app.Relogio.Agora, salvo.CreatedAt);
    }

    [Fact]
    public async Task AlterarOffline_GuardaAHoraDoCampoEMarcaPendente()
    {
        _app.Relogio.Avancar(TimeSpan.FromMinutes(10));

        await using (var banco = _app.Fabrica.Criar())
        {
            (await banco.Clientes.SingleAsync(c => c.Id == _app.Cliente.Id, _ct)).Telefone = "67999998888";
            await banco.SaveChangesAsync(_ct);
        }

        await using var leitura = _app.Fabrica.Criar();
        var salvo = await leitura.Clientes.SingleAsync(c => c.Id == _app.Cliente.Id, _ct);

        Assert.Equal(_app.Relogio.Agora, salvo.VersoesCampos[nameof(Cliente.Telefone)]);
        Assert.False(salvo.VersoesCampos.ContainsKey(nameof(Cliente.Nome)));
        Assert.Equal(StatusSincronizacao.Pendente, _app.StatusDe<Cliente>(_app.Cliente.Id));
    }

    [Fact]
    public async Task ExcluirOffline_ViraExclusaoLogicaPendente()
    {
        await using (var banco = _app.Fabrica.Criar())
        {
            banco.Clientes.Remove(await banco.Clientes.SingleAsync(c => c.Id == _app.Cliente.Id, _ct));
            await banco.SaveChangesAsync(_ct);
        }

        await using var leitura = _app.Fabrica.Criar();
        var excluido = await leitura.Clientes.IgnoreQueryFilters().SingleAsync(c => c.Id == _app.Cliente.Id, _ct);

        Assert.NotNull(excluido.DeletedAt);
        Assert.False(await leitura.Clientes.AnyAsync(c => c.Id == _app.Cliente.Id, _ct));
        Assert.Equal(StatusSincronizacao.Pendente, _app.StatusDe<Cliente>(_app.Cliente.Id));
    }

    public void Dispose() => _app.Dispose();
}
