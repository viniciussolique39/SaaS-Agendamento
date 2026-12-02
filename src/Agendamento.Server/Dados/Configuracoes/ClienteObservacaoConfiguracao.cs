using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class ClienteObservacaoConfiguracao : ConfiguracaoSincronizavel<ClienteObservacao>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<ClienteObservacao> builder)
    {
        builder.Property(e => e.Texto).HasMaxLength(2000);

        builder.HasOne<Cliente>().WithMany().HasForeignKey(e => e.ClienteId);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(e => e.AutorId);
    }
}
