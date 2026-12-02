using AgendamentoLocal.Server.Auditoria;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace AgendamentoLocal.Server.Dados.Interceptadores;

/// <summary>Preenche quem e quando criou/alterou, o dispositivo de origem e a versão de cada campo alterado.</summary>
public sealed class CarimboInterceptor(ContextoAuditoria auditoria, TimeProvider relogio) : InterceptadorGravacao
{
    protected override void AoGravar(DbContext contexto)
    {
        var agora = relogio.GetUtcNow().UtcDateTime;

        foreach (var entrada in contexto.ChangeTracker.Entries<EntidadeRastreavel>())
        {
            if (entrada.State == EntityState.Added)
                CarimbarCriacao(entrada, agora);
            else if (entrada.State == EntityState.Modified)
                CarimbarAlteracao(entrada, agora);
        }
    }

    // Registros criados offline chegam com a data e o autor do celular: esses são mantidos.
    void CarimbarCriacao(EntityEntry<EntidadeRastreavel> entrada, DateTime agora)
    {
        if (entrada.Entity.CreatedAt == default)
        {
            entrada.Property(e => e.CreatedAt).CurrentValue = agora;
            entrada.Property(e => e.CreatedBy).CurrentValue = auditoria.UsuarioId;
        }

        entrada.Property(e => e.UpdatedAt).CurrentValue = agora;
        entrada.Property(e => e.UpdatedBy).CurrentValue = auditoria.UsuarioId;

        if (entrada.Entity is EntidadeSincronizavel { OriginDeviceId: null })
            entrada.Property(nameof(EntidadeSincronizavel.OriginDeviceId)).CurrentValue = auditoria.DispositivoId;
    }

    void CarimbarAlteracao(EntityEntry<EntidadeRastreavel> entrada, DateTime agora)
    {
        entrada.Property(e => e.CreatedAt).IsModified = false;
        entrada.Property(e => e.CreatedBy).IsModified = false;
        entrada.Property(e => e.UpdatedAt).CurrentValue = agora;
        entrada.Property(e => e.UpdatedBy).CurrentValue = auditoria.UsuarioId;

        if (entrada.Entity is EntidadeSincronizavel)
            AtualizarVersoesCampos(entrada, agora);
    }

    // Quem grava as versões explicitamente (a sincronização, com a hora de cada campo no celular) manda.
    static void AtualizarVersoesCampos(EntityEntry<EntidadeRastreavel> entrada, DateTime agora)
    {
        var propriedade = entrada.Property(nameof(EntidadeSincronizavel.VersoesCampos));

        if (propriedade.IsModified)
            return;
        var versoes = new Dictionary<string, DateTime>((Dictionary<string, DateTime>)propriedade.CurrentValue!);

        foreach (var campo in SerializadorAuditoria.CamposAlterados(entrada))
            versoes[campo.Metadata.Name] = agora;

        propriedade.CurrentValue = versoes;
    }
}
