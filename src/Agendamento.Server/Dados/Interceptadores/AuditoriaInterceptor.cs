using AgendamentoLocal.Server.Auditoria;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace AgendamentoLocal.Server.Dados.Interceptadores;

/// <summary>Grava no AuditLog, na mesma transação, toda criação, alteração, exclusão e restauração.</summary>
public sealed class AuditoriaInterceptor(ContextoAuditoria auditoria, TimeProvider relogio) : InterceptadorGravacao
{
    protected override void AoGravar(DbContext contexto)
    {
        var registros = contexto.ChangeTracker.Entries<EntidadeRastreavel>()
            .Select(entrada => (entrada, acao: IdentificarAcao(entrada)))
            .Where(item => item.acao is not null)
            .Select(item => CriarRegistro(item.entrada, item.acao!.Value))
            .ToList();

        contexto.AddRange(registros);
    }

    static AcaoAuditoria? IdentificarAcao(EntityEntry<EntidadeRastreavel> entrada)
    {
        if (entrada.State == EntityState.Added)
            return AcaoAuditoria.Criou;

        if (entrada.State != EntityState.Modified)
            return null;

        var exclusao = entrada.Property(e => e.DeletedAt);

        return (exclusao.OriginalValue, exclusao.CurrentValue) switch
        {
            (null, not null) => AcaoAuditoria.Excluiu,
            (not null, null) => AcaoAuditoria.Restaurou,
            _ => SerializadorAuditoria.CamposAlterados(entrada).Any() ? AcaoAuditoria.Alterou : null
        };
    }

    AuditLog CriarRegistro(EntityEntry<EntidadeRastreavel> entrada, AcaoAuditoria acao) => new()
    {
        DataHora = relogio.GetUtcNow().UtcDateTime,
        UsuarioId = auditoria.UsuarioId,
        UsuarioNome = auditoria.UsuarioNome,
        DispositivoId = auditoria.DispositivoId,
        Origem = auditoria.Origem,
        Ip = auditoria.Ip,
        Entidade = entrada.Metadata.ClrType.Name,
        RegistroId = entrada.Entity.Id.ToString(),
        Acao = acao,
        Antes = SerializadorAuditoria.Antes(entrada),
        Depois = SerializadorAuditoria.Depois(entrada)
    };
}
