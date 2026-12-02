using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class AgendamentoServicoConfiguracao : ConfiguracaoSincronizavel<AgendamentoServico>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<AgendamentoServico> builder)
    {
        builder.HasOne<Agendamento>().WithMany().HasForeignKey(e => e.AgendamentoId);
        builder.HasOne<Servico>().WithMany().HasForeignKey(e => e.ServicoId);
    }
}
