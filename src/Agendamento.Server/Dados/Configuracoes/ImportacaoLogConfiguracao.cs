using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class ImportacaoLogConfiguracao : IEntityTypeConfiguration<ImportacaoLog>
{
    public void Configure(EntityTypeBuilder<ImportacaoLog> builder)
    {
        builder.Property(e => e.Arquivo).HasMaxLength(260);

        builder.HasOne<Usuario>().WithMany().HasForeignKey(e => e.UsuarioId);
    }
}
