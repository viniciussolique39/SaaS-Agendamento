using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class ProfissionalConfiguracao : ConfiguracaoSincronizavel<Profissional>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<Profissional> builder)
    {
        builder.Property(e => e.Nome).HasMaxLength(120);
        builder.Property(e => e.Telefone).HasMaxLength(20);
        builder.Property(e => e.Cor).HasMaxLength(9);
    }
}
