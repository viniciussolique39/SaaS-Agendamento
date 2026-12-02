using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class ComandaItemConfiguracao : ConfiguracaoSincronizavel<ComandaItem>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<ComandaItem> builder)
    {
        builder.Property(e => e.Descricao).HasMaxLength(200);

        builder.HasOne<Comanda>().WithMany().HasForeignKey(e => e.ComandaId);
        builder.HasOne<Profissional>().WithMany().HasForeignKey(e => e.ProfissionalId);
    }
}
