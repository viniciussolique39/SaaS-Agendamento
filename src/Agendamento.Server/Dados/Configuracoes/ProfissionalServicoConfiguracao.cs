using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class ProfissionalServicoConfiguracao : ConfiguracaoSincronizavel<ProfissionalServico>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<ProfissionalServico> builder)
    {
        builder.HasIndex(e => new { e.ProfissionalId, e.ServicoId }).IsUnique().HasFilter("DeletedAt IS NULL");

        builder.HasOne<Profissional>().WithMany().HasForeignKey(e => e.ProfissionalId);
        builder.HasOne<Servico>().WithMany().HasForeignKey(e => e.ServicoId);
    }
}
