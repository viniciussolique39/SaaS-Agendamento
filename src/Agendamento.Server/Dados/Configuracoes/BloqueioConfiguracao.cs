using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class BloqueioConfiguracao : ConfiguracaoSincronizavel<Bloqueio>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<Bloqueio> builder)
    {
        builder.Property(e => e.Motivo).HasMaxLength(200);
        builder.HasIndex(e => new { e.Inicio, e.Fim });

        builder.HasOne<Profissional>().WithMany().HasForeignKey(e => e.ProfissionalId);
    }
}
