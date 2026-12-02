using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class NegocioConfiguracao : ConfiguracaoRastreavel<Negocio>
{
    protected override void ConfigurarEntidade(EntityTypeBuilder<Negocio> builder)
    {
        builder.Property(e => e.Nome).HasMaxLength(120);
        builder.Property(e => e.FusoHorario).HasMaxLength(64);
        builder.HasIndex(e => e.ServerId).IsUnique();
    }
}
