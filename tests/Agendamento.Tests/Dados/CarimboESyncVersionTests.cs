using AgendamentoLocal.Tests.Infra;

namespace AgendamentoLocal.Tests.Dados;

public sealed class CarimboESyncVersionTests : IDisposable
{
    readonly BancoDeTeste _banco = new();
    readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Criar_PreencheCarimbosEmUtc()
    {
        var servico = await _banco.GravarAsync(new Servico { Nome = "Corte", Preco = 45m, DuracaoMinutos = 30 });

        await using var db = _banco.NovoContexto();
        var lido = await db.Servicos.SingleAsync(s => s.Id == servico.Id, _ct);

        Assert.Equal(_banco.Relogio.Agora, lido.CreatedAt);
        Assert.Equal(DateTimeKind.Utc, lido.CreatedAt.Kind);
        Assert.Equal(_banco.Auditoria.UsuarioId, lido.CreatedBy);
        Assert.Equal(lido.CreatedAt, lido.UpdatedAt);
    }

    [Fact]
    public async Task Alterar_AtualizaUpdatedAtSemMexerNaCriacao()
    {
        var servico = await _banco.GravarAsync(new Servico { Nome = "Barba", Preco = 30m, DuracaoMinutos = 20 });
        var criadoEm = _banco.Relogio.Agora;

        _banco.Relogio.Avancar(TimeSpan.FromHours(2));
        var lido = await AlterarPrecoAsync(servico.Id, 35m);

        Assert.Equal(criadoEm, lido.CreatedAt);
        Assert.Equal(_banco.Relogio.Agora, lido.UpdatedAt);
    }

    [Fact]
    public async Task Alterar_GuardaAVersaoDoCampoAlterado()
    {
        var servico = await _banco.GravarAsync(new Servico { Nome = "Sobrancelha", Preco = 20m, DuracaoMinutos = 15 });

        _banco.Relogio.Avancar(TimeSpan.FromMinutes(5));
        var lido = await AlterarPrecoAsync(servico.Id, 25m);

        Assert.Equal(_banco.Relogio.Agora, lido.VersoesCampos[nameof(Servico.Preco)]);
        Assert.False(lido.VersoesCampos.ContainsKey(nameof(Servico.Nome)));
    }

    [Fact]
    public async Task CadaGravacao_RecebeSyncVersionMaior()
    {
        var primeiro = await _banco.GravarAsync(new Produto { Nome = "Pomada", Preco = 40m });
        var segundo = await _banco.GravarAsync(new Produto { Nome = "Shampoo", Preco = 35m });
        var alterado = await AlterarPrecoAsync(await CriarServicoAsync(), 50m);

        Assert.True(primeiro.SyncVersion > 0);
        Assert.True(segundo.SyncVersion > primeiro.SyncVersion);
        Assert.True(alterado.SyncVersion > segundo.SyncVersion);
    }

    [Fact]
    public async Task VariosRegistrosNoMesmoSave_RecebemVersoesDistintas()
    {
        await using var db = _banco.NovoContexto();
        db.Produtos.AddRange([new Produto { Nome = "Gel", Preco = 25m }, new Produto { Nome = "Óleo", Preco = 30m }]);
        await db.SaveChangesAsync(_ct);

        var versoes = await db.Produtos.Select(p => p.SyncVersion).ToListAsync(_ct);

        Assert.Equal(2, versoes.Distinct().Count());
    }

    [Fact]
    public async Task Excluir_TambemGeraNovaSyncVersion()
    {
        var produto = await _banco.GravarAsync(new Produto { Nome = "Cera", Preco = 28m });

        await using var db = _banco.NovoContexto();
        db.Remove(await db.Produtos.SingleAsync(_ct));
        await db.SaveChangesAsync(_ct);

        var excluido = await db.Produtos.IgnoreQueryFilters().AsNoTracking().SingleAsync(_ct);
        Assert.True(excluido.SyncVersion > produto.SyncVersion);
    }

    async Task<Guid> CriarServicoAsync() =>
        (await _banco.GravarAsync(new Servico { Nome = "Pezinho", Preco = 15m, DuracaoMinutos = 10 })).Id;

    async Task<Servico> AlterarPrecoAsync(Guid servicoId, decimal preco)
    {
        await using (var db = _banco.NovoContexto())
        {
            (await db.Servicos.SingleAsync(s => s.Id == servicoId, _ct)).Preco = preco;
            await db.SaveChangesAsync(_ct);
        }

        await using var leitura = _banco.NovoContexto();
        return await leitura.Servicos.SingleAsync(s => s.Id == servicoId, _ct);
    }

    public void Dispose() => _banco.Dispose();
}
