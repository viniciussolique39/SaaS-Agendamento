using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace AgendamentoLocal.Mobile.Dados;

/// <summary>
/// Toda gravação feita no celular: exclusão vira lógica, carimba quem/quando, guarda a hora de cada
/// campo alterado (para o servidor resolver conflitos campo a campo) e marca o registro como pendente.
/// </summary>
public static class GravacaoLocal
{
    static readonly HashSet<string> _controle =
    [
        nameof(EntidadeSincronizavel.Id), nameof(EntidadeSincronizavel.CreatedAt), nameof(EntidadeSincronizavel.CreatedBy),
        nameof(EntidadeSincronizavel.UpdatedAt), nameof(EntidadeSincronizavel.UpdatedBy), nameof(EntidadeSincronizavel.SyncVersion),
        nameof(EntidadeSincronizavel.OriginDeviceId), nameof(EntidadeSincronizavel.VersoesCampos), BancoLocal.CampoStatus
    ];

    public static void Preparar(ChangeTracker rastreador, SessaoLocal sessao, DateTime agora)
    {
        foreach (var entrada in rastreador.Entries<EntidadeSincronizavel>().ToList())
        {
            if (entrada.State == EntityState.Deleted)
                ExcluirLogicamente(entrada, sessao, agora);
            else if (entrada.State == EntityState.Added)
                CarimbarCriacao(entrada, sessao, agora);
            else if (entrada.State == EntityState.Modified)
                CarimbarAlteracao(entrada, sessao, agora);
        }
    }

    static void ExcluirLogicamente(EntityEntry<EntidadeSincronizavel> entrada, SessaoLocal sessao, DateTime agora)
    {
        entrada.State = EntityState.Unchanged;
        entrada.Property(e => e.DeletedAt).CurrentValue = agora;
        entrada.Property(e => e.DeletedBy).CurrentValue = sessao.UsuarioId;
        CarimbarAlteracao(entrada, sessao, agora);
    }

    static void CarimbarCriacao(EntityEntry<EntidadeSincronizavel> entrada, SessaoLocal sessao, DateTime agora)
    {
        entrada.Entity.CreatedAt = agora;
        entrada.Entity.CreatedBy = sessao.UsuarioId;
        entrada.Entity.UpdatedAt = agora;
        entrada.Entity.UpdatedBy = sessao.UsuarioId;
        entrada.Entity.OriginDeviceId ??= sessao.DispositivoId;
        entrada.Property<StatusSincronizacao>(BancoLocal.CampoStatus).CurrentValue = StatusSincronizacao.Pendente;
    }

    static void CarimbarAlteracao(EntityEntry<EntidadeSincronizavel> entrada, SessaoLocal sessao, DateTime agora)
    {
        var alterados = entrada.Properties
            .Where(p => p.IsModified && !_controle.Contains(p.Metadata.Name) && !Equals(p.OriginalValue, p.CurrentValue))
            .Select(p => p.Metadata.Name)
            .ToList();

        if (alterados.Count == 0)
            return;

        var versoes = new Dictionary<string, DateTime>(entrada.Entity.VersoesCampos);
        alterados.ForEach(campo => versoes[campo] = agora);

        entrada.Property(e => e.VersoesCampos).CurrentValue = versoes;
        entrada.Property(e => e.UpdatedAt).CurrentValue = agora;
        entrada.Property(e => e.UpdatedBy).CurrentValue = sessao.UsuarioId;
        entrada.Property<StatusSincronizacao>(BancoLocal.CampoStatus).CurrentValue = StatusSincronizacao.Pendente;
    }
}
