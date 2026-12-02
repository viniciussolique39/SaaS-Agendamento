using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class ListaEsperaConfiguracao : ConfiguracaoSincronizavel<ListaEspera>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<ListaEspera> builder)
    {
        builder.Property(e => e.Observacao).HasMaxLength(1000);
        builder.HasIndex(e => new { e.Data, e.Status });

        builder.HasOne<Cliente>().WithMany().HasForeignKey(e => e.ClienteId);
        builder.HasOne<Servico>().WithMany().HasForeignKey(e => e.ServicoId);
        builder.HasOne<Profissional>().WithMany().HasForeignKey(e => e.ProfissionalId);
    }
}
