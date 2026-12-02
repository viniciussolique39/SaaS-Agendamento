using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class ProdutoConfiguracao : ConfiguracaoSincronizavel<Produto>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<Produto> builder)
    {
        builder.Property(e => e.Nome).HasMaxLength(120);
    }
}
