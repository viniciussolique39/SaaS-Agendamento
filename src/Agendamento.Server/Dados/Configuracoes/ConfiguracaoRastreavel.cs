using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public abstract class ConfiguracaoRastreavel<T> : IEntityTypeConfiguration<T> where T : EntidadeRastreavel
{
    public const string FiltroExclusaoLogica = "ExclusaoLogica";

    public virtual void Configure(EntityTypeBuilder<T> builder)
    {
        builder.HasQueryFilter(FiltroExclusaoLogica, e => e.DeletedAt == null);

        ConfigurarEntidade(builder);
    }

    protected abstract void ConfigurarEntidade(EntityTypeBuilder<T> builder);
}
