using AgendamentoLocal.Server.Auditoria;

namespace AgendamentoLocal.Server.Dados.Interceptadores;

/// <summary>Transforma todo Remove() em exclusão lógica (DeletedAt/DeletedBy). Nada é apagado do banco.</summary>
public sealed class ExclusaoLogicaInterceptor(ContextoAuditoria auditoria, TimeProvider relogio) : InterceptadorGravacao
{
    protected override void AoGravar(DbContext contexto)
    {
        GarantirSemExclusaoFisica(contexto);

        var excluidos = contexto.ChangeTracker.Entries<EntidadeRastreavel>()
            .Where(e => e.State == EntityState.Deleted)
            .ToList();

        foreach (var entrada in excluidos)
        {
            entrada.State = EntityState.Unchanged;
            entrada.Property(e => e.DeletedAt).CurrentValue = relogio.GetUtcNow().UtcDateTime;
            entrada.Property(e => e.DeletedBy).CurrentValue = auditoria.UsuarioId;
        }
    }

    static void GarantirSemExclusaoFisica(DbContext contexto)
    {
        var entrada = contexto.ChangeTracker.Entries()
            .FirstOrDefault(e => e.State == EntityState.Deleted && e.Entity is not EntidadeRastreavel);

        if (entrada is not null)
            throw new InvalidOperationException($"Exclusão não permitida para {entrada.Metadata.ClrType.Name}.");
    }
}
