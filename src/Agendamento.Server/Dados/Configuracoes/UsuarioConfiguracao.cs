using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class UsuarioConfiguracao : ConfiguracaoRastreavel<Usuario>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<Usuario> builder)
    {
        builder.Property(e => e.Nome).HasMaxLength(120);
        builder.Property(e => e.Login).HasMaxLength(60);
        builder.HasIndex(e => e.Login).IsUnique().HasFilter("DeletedAt IS NULL");

        builder.HasOne<Profissional>().WithMany().HasForeignKey(e => e.ProfissionalId);
    }
}
