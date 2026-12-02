using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class ReciboConfiguracao : ConfiguracaoSincronizavel<Recibo>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<Recibo> builder)
    {
        builder.HasIndex(e => e.Numero).IsUnique();

        builder.HasOne<Comanda>().WithMany().HasForeignKey(e => e.ComandaId);
    }
}
