using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AgendamentoLocal.Server.Dados.Interceptadores;

/// <summary>Base dos interceptors: a mesma regra roda no SaveChanges síncrono e no assíncrono.</summary>
public abstract class InterceptadorGravacao : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is { } contexto)
            AoGravar(contexto);

        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } contexto)
            AoGravar(contexto);

        return ValueTask.FromResult(result);
    }

    protected abstract void AoGravar(DbContext contexto);
}
