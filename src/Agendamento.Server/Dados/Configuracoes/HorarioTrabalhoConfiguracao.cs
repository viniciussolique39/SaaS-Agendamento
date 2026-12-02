using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class HorarioTrabalhoConfiguracao : ConfiguracaoSincronizavel<HorarioTrabalho>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<HorarioTrabalho> builder)
    {
        builder.HasIndex(e => new { e.ProfissionalId, e.DiaSemana });

        builder.HasOne<Profissional>().WithMany().HasForeignKey(e => e.ProfissionalId);
    }
}
