namespace AgendamentoLocal.Server.Dados.Interceptadores;

public sealed class AuditLogSomenteInclusaoInterceptor : InterceptadorGravacao
{
    protected override void AoGravar(DbContext contexto)
    {
        var violou = contexto.ChangeTracker.Entries<AuditLog>()
            .Any(e => e.State is EntityState.Modified or EntityState.Deleted);

        if (violou)
            throw new InvalidOperationException("Registros de auditoria não podem ser alterados nem apagados.");
    }
}
