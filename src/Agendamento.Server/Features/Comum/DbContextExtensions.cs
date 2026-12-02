using AgendamentoLocal.Server.Dados;

namespace AgendamentoLocal.Server.Features.Comum;

public static class DbContextExtensions
{
    // Ids vêm do cliente (GUID gerado offline); um Id repetido, mesmo de registro excluído, é conflito.
    public static Task<bool> IdEmUsoAsync<T>(this AgendamentoDbContext db, Guid id) where T : EntidadeRastreavel =>
        db.Set<T>().IgnoreQueryFilters().AnyAsync(e => e.Id == id);

    public static Erro IdRepetido() => Erro.Conflito("Já existe um registro com este Id.");

    /// <summary>Executa leitura e gravação numa transação única (BEGIN IMMEDIATE no SQLite), evitando corrida entre a checagem e o save.</summary>
    public static async Task<Resultado<T>> EmTransacaoAsync<T>(this AgendamentoDbContext db, Func<Task<Resultado<T>>> operacao)
    {
        await using var transacao = await db.Database.BeginTransactionAsync();
        var resultado = await operacao();

        if (resultado.Sucesso)
            await transacao.CommitAsync();

        return resultado;
    }
}
