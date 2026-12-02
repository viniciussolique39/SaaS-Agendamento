using AgendamentoLocal.Server.Auditoria;
using Microsoft.Data.Sqlite;

namespace AgendamentoLocal.Tests.Infra;

/// <summary>SQLite em memória com a migration real e as mesmas regras de gravação do servidor.</summary>
public sealed class BancoDeTeste : IDisposable
{
    readonly SqliteConnection _conexao = new("DataSource=:memory:");

    public RelogioFixo Relogio { get; } = new();

    public ContextoAuditoria Auditoria { get; } = new()
    {
        UsuarioId = Guid.NewGuid(),
        UsuarioNome = "Recepção Teste",
        Origem = OrigemAuditoria.Web,
        Ip = "192.168.0.10"
    };

    public BancoDeTeste()
    {
        _conexao.Open();

        using var db = NovoContexto();
        db.Database.Migrate();
    }

    public AgendamentoDbContext NovoContexto() => new(
        new DbContextOptionsBuilder<AgendamentoDbContext>()
            .UseSqlite(_conexao)
            .AdicionarRegrasAgendamento(Auditoria, Relogio)
            .Options);

    public async Task<T> GravarAsync<T>(T entidade) where T : class
    {
        await using var db = NovoContexto();
        db.Add(entidade);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return entidade;
    }

    public async Task<List<AuditLog>> AuditoriaDeAsync(Guid registroId)
    {
        await using var db = NovoContexto();

        return await db.AuditLogs
            .Where(a => a.RegistroId == registroId.ToString())
            .OrderBy(a => a.DataHora)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    public void Dispose() => _conexao.Dispose();
}
