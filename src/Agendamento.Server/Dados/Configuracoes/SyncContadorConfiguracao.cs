using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Server.Dados.Configuracoes;

public sealed class SyncContadorConfiguracao : IEntityTypeConfiguration<SyncContador>
{
    public void Configure(EntityTypeBuilder<SyncContador> builder)
    {
        builder.ToTable("SyncContador");
        builder.HasData(new SyncContador { Id = SyncContador.IdUnico, Valor = 0 });
    }
}
