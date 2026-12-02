using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class PagamentoConfiguracao : ConfiguracaoSincronizavel<Pagamento>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<Pagamento> builder)
    {
        builder.HasOne<Comanda>().WithMany().HasForeignKey(e => e.ComandaId);
    }
}
