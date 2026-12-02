using AgendamentoLocal.Server.Dados.Conversores;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public abstract class ConfiguracaoSincronizavel<T> : ConfiguracaoRastreavel<T> where T : EntidadeSincronizavel
{
    public override void Configure(EntityTypeBuilder<T> builder)
    {
        builder.HasIndex(e => e.SyncVersion);
        builder.Property(e => e.VersoesCampos).HasConversion(new VersoesCamposConverter(), new VersoesCamposComparer());

        base.Configure(builder);
    }
}
