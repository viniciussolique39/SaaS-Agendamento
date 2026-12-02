using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class RecorrenciaConfiguracao : ConfiguracaoSincronizavel<Recorrencia>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<Recorrencia> builder)
    {
        builder.HasOne<Cliente>().WithMany().HasForeignKey(e => e.ClienteId);
        builder.HasOne<Servico>().WithMany().HasForeignKey(e => e.ServicoId);
        builder.HasOne<Profissional>().WithMany().HasForeignKey(e => e.ProfissionalId);
    }
}
