namespace AgendamentoLocal.Server.Dados.Interceptadores;

/// <summary>Dá a cada registro criado ou alterado um número de versão global e crescente, gerado pelo servidor.</summary>
public sealed class SyncVersionInterceptor : InterceptadorGravacao
{
    protected override void AoGravar(DbContext contexto)
    {
        var entradas = contexto.ChangeTracker.Entries<EntidadeSincronizavel>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified)
            .ToList();

        if (entradas.Count == 0)
            return;

        var versao = ReservarVersoes(contexto, entradas.Count) - entradas.Count;

        foreach (var entrada in entradas)
            entrada.Property(e => e.SyncVersion).CurrentValue = ++versao;
    }

    // UPDATE ... RETURNING é atômico e, dentro da transação do SaveChanges, segura a escrita até o commit.
    static long ReservarVersoes(DbContext contexto, int quantidade) =>
        contexto.Database
            .SqlQuery<long>($"UPDATE SyncContador SET Valor = Valor + {quantidade} WHERE Id = {SyncContador.IdUnico} RETURNING Valor")
            .AsEnumerable()
            .Single();
}
