using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class AuditLogConfiguracao : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.Property(e => e.Entidade).HasMaxLength(60);
        builder.Property(e => e.RegistroId).HasMaxLength(60);
        builder.Property(e => e.UsuarioNome).HasMaxLength(120);
        builder.Property(e => e.Ip).HasMaxLength(45);

        builder.HasIndex(e => e.DataHora);
        builder.HasIndex(e => new { e.Entidade, e.RegistroId });
        builder.HasIndex(e => e.UsuarioId);
    }
}
