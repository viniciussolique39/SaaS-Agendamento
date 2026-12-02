using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendamentoLocal.Mobile.Dados;

public static class ModeloLocal
{
    public static void Configurar(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EstadoLocal>().HasKey(e => e.Chave);
        modelBuilder.Entity<Negocio>().HasKey(n => n.Id);

        ConfigurarSincronizavel<Servico>(modelBuilder);
        ConfigurarSincronizavel<Profissional>(modelBuilder);
        ConfigurarSincronizavel<ProfissionalServico>(modelBuilder);
        ConfigurarSincronizavel<HorarioTrabalho>(modelBuilder);
        ConfigurarSincronizavel<Bloqueio>(modelBuilder);
        ConfigurarSincronizavel<Cliente>(modelBuilder).HasIndex(c => c.Nome);
        ConfigurarSincronizavel<ClienteObservacao>(modelBuilder);
        ConfigurarSincronizavel<Agendamento>(modelBuilder).HasIndex(a => new { a.ProfissionalId, a.Inicio });
        ConfigurarSincronizavel<AgendamentoServico>(modelBuilder);
        ConfigurarSincronizavel<Recorrencia>(modelBuilder);
        ConfigurarSincronizavel<ListaEspera>(modelBuilder);
        ConfigurarSincronizavel<Produto>(modelBuilder);
        ConfigurarSincronizavel<Comanda>(modelBuilder);
        ConfigurarSincronizavel<ComandaItem>(modelBuilder);
        ConfigurarSincronizavel<Pagamento>(modelBuilder);
        ConfigurarSincronizavel<Recibo>(modelBuilder);
    }

    // Sem chaves estrangeiras: os registros chegam em qualquer ordem na sincronização.
    static EntityTypeBuilder<T> ConfigurarSincronizavel<T>(ModelBuilder modelBuilder) where T : EntidadeSincronizavel
    {
        var entidade = modelBuilder.Entity<T>();

        entidade.HasKey(e => e.Id);
        entidade.HasQueryFilter(e => e.DeletedAt == null);
        entidade.Property(e => e.VersoesCampos).HasConversion(new VersoesCamposConverter(), new VersoesCamposComparer());
        entidade.Property<StatusSincronizacao>(BancoLocal.CampoStatus).HasDefaultValue(StatusSincronizacao.Sincronizado);
        entidade.HasIndex(BancoLocal.CampoStatus);

        return entidade;
    }
}
