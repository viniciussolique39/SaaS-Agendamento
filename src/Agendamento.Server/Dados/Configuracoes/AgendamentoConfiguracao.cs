using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class AgendamentoConfiguracao : ConfiguracaoSincronizavel<Agendamento>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<Agendamento> builder)
    {
        builder.HasIndex(e => new { e.ProfissionalId, e.Inicio });

        builder.HasOne<Cliente>().WithMany().HasForeignKey(e => e.ClienteId);
        builder.HasOne<Profissional>().WithMany().HasForeignKey(e => e.ProfissionalId);
        builder.HasOne<Recorrencia>().WithMany().HasForeignKey(e => e.RecorrenciaId);
    }
}
