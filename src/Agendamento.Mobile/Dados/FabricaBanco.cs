namespace AgendamentoLocal.Mobile.Dados;

/// <summary>Um BancoLocal novo por operação: o rastreamento do EF não acumula entre telas.</summary>
public sealed class FabricaBanco(string caminho, SessaoLocal sessao, TimeProvider relogio)
{
    readonly DbContextOptions<BancoLocal> _opcoes = new DbContextOptionsBuilder<BancoLocal>().UseSqlite($"Data Source={caminho}").Options;

    public BancoLocal Criar() => new(_opcoes, sessao, relogio);

    public async Task InicializarAsync()
    {
        await using var banco = Criar();
        await banco.Database.EnsureCreatedAsync();
    }
}
