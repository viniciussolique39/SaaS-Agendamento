using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class DispositivoConfiguracao : ConfiguracaoRastreavel<Dispositivo>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<Dispositivo> builder)
    {
        builder.Property(e => e.DeviceId).HasMaxLength(100);
        builder.Property(e => e.Nome).HasMaxLength(120);
        builder.HasIndex(e => e.DeviceId).IsUnique().HasFilter("DeletedAt IS NULL");

        builder.HasOne<Usuario>().WithMany().HasForeignKey(e => e.UsuarioId);
    }
}
