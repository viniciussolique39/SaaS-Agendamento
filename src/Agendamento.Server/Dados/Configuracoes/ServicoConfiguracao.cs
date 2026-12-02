using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class ServicoConfiguracao : ConfiguracaoSincronizavel<Servico>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<Servico> builder)
    {
        builder.Property(e => e.Nome).HasMaxLength(120);
        builder.Property(e => e.Descricao).HasMaxLength(1000);
    }
}
