using AgendamentoLocal.Tests.Infra;

namespace AgendamentoLocal.Tests.Dados;

public sealed class ExclusaoLogicaTests : IDisposable
{
    readonly BancoDeTeste _banco = new();
    readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Remover_MarcaComoExcluidoSemApagarALinha()
    {
        var cliente = await _banco.GravarAsync(new Cliente { Nome = "Ana" });

        await using (var db = _banco.NovoContexto())
        {
            db.Remove(await db.Clientes.SingleAsync(_ct));
            await db.SaveChangesAsync(_ct);
        }

        await using var leitura = _banco.NovoContexto();
        var excluido = await leitura.Clientes.IgnoreQueryFilters().SingleAsync(c => c.Id == cliente.Id, _ct);

        Assert.Equal(_banco.Relogio.Agora, excluido.DeletedAt);
        Assert.Equal(_banco.Auditoria.UsuarioId, excluido.DeletedBy);
        Assert.False(await leitura.Clientes.AnyAsync(_ct));
    }

    [Fact]
    public async Task Restaurar_VoltaAAparecerNaConsultaPadrao()
    {
        var cliente = await _banco.GravarAsync(new Cliente { Nome = "Bruno", DeletedAt = DateTime.UtcNow });

        await using (var db = _banco.NovoContexto())
        {
            var excluido = await db.Clientes.IgnoreQueryFilters().SingleAsync(_ct);
            excluido.DeletedAt = null;
            excluido.DeletedBy = null;
            await db.SaveChangesAsync(_ct);
        }

        await using var leitura = _banco.NovoContexto();
        Assert.True(await leitura.Clientes.AnyAsync(c => c.Id == cliente.Id, _ct));
    }

    [Fact]
    public async Task RemoverEntidadeSemExclusaoLogica_LancaExcecao()
    {
        var dispositivo = await CriarDispositivoAsync();
        var log = await _banco.GravarAsync(new SyncLog { DispositivoId = dispositivo.Id, Inicio = DateTime.UtcNow });

        await using var db = _banco.NovoContexto();
        db.Remove(await db.SyncLogs.SingleAsync(l => l.Id == log.Id, _ct));

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(_ct));
    }

    async Task<Dispositivo> CriarDispositivoAsync()
    {
        var usuario = await _banco.GravarAsync(new Usuario { Nome = "Admin", Login = "admin", SenhaHash = "hash" });

        return await _banco.GravarAsync(new Dispositivo
        {
            DeviceId = "android-1",
            Nome = "Celular da recepção",
            TokenHash = "hash",
            UsuarioId = usuario.Id
        });
    }

    public void Dispose() => _banco.Dispose();
}
