using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class ClienteConfiguracao : ConfiguracaoSincronizavel<Cliente>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<Cliente> builder)
    {
        builder.Property(e => e.Nome).HasMaxLength(120);
        builder.Property(e => e.Telefone).HasMaxLength(20);
        builder.Property(e => e.Email).HasMaxLength(200);
        builder.Property(e => e.Observacoes).HasMaxLength(2000);

        builder.HasIndex(e => e.Nome);
        builder.HasIndex(e => e.Telefone);
    }
}
