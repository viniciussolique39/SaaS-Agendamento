using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class ComandaConfiguracao : ConfiguracaoSincronizavel<Comanda>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<Comanda> builder)
    {
        builder.HasOne<Agendamento>().WithMany().HasForeignKey(e => e.AgendamentoId);
        builder.HasOne<Cliente>().WithMany().HasForeignKey(e => e.ClienteId);
        builder.HasOne<Profissional>().WithMany().HasForeignKey(e => e.ProfissionalId);
    }
}
