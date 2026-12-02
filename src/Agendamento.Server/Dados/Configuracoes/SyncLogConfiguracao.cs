using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class SyncLogConfiguracao : IEntityTypeConfiguration<SyncLog>
{
    public void Configure(EntityTypeBuilder<SyncLog> builder)
    {
        builder.Property(e => e.Erro).HasMaxLength(2000);
        builder.HasIndex(e => new { e.DispositivoId, e.Inicio });

        builder.HasOne<Dispositivo>().WithMany().HasForeignKey(e => e.DispositivoId);
    }
}
