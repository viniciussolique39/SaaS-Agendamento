using AgendamentoLocal.Server.Dados.Conversores;

namespace AgendamentoLocal.Server.Dados;

public sealed class AgendamentoDbContext(DbContextOptions<AgendamentoDbContext> options) : DbContext(options)
{
    public DbSet<Negocio> Negocios => Set<Negocio>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Dispositivo> Dispositivos => Set<Dispositivo>();

    public DbSet<Servico> Servicos => Set<Servico>();
    public DbSet<Profissional> Profissionais => Set<Profissional>();
    public DbSet<ProfissionalServico> ProfissionaisServicos => Set<ProfissionalServico>();
    public DbSet<HorarioTrabalho> HorariosTrabalho => Set<HorarioTrabalho>();
    public DbSet<Bloqueio> Bloqueios => Set<Bloqueio>();

    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<ClienteObservacao> ClientesObservacoes => Set<ClienteObservacao>();

    public DbSet<Agendamento> Agendamentos => Set<Agendamento>();
    public DbSet<AgendamentoServico> AgendamentosServicos => Set<AgendamentoServico>();
    public DbSet<Recorrencia> Recorrencias => Set<Recorrencia>();
    public DbSet<ListaEspera> ListasEspera => Set<ListaEspera>();

    public DbSet<Produto> Produtos => Set<Produto>();
    public DbSet<Comanda> Comandas => Set<Comanda>();
    public DbSet<ComandaItem> ComandasItens => Set<ComandaItem>();
    public DbSet<Pagamento> Pagamentos => Set<Pagamento>();
    public DbSet<Recibo> Recibos => Set<Recibo>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SyncLog> SyncLogs => Set<SyncLog>();
    public DbSet<ImportacaoLog> ImportacoesLog => Set<ImportacaoLog>();
    public DbSet<SyncContador> SyncContador => Set<SyncContador>();

    // Uma transação por gravação: o SyncVersion reservado e os registros que o usam ficam visíveis
    // juntos, então um pull nunca "pula" uma versão que ainda não foi confirmada.
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        if (Database.CurrentTransaction is not null)
            return base.SaveChanges(acceptAllChangesOnSuccess);

        using var transacao = Database.BeginTransaction();
        var alterados = base.SaveChanges(acceptAllChangesOnSuccess);
        transacao.Commit();

        return alterados;
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is not null)
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

        await using var transacao = await Database.BeginTransactionAsync(cancellationToken);
        var alterados = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        await transacao.CommitAsync(cancellationToken);

        return alterados;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AgendamentoDbContext).Assembly);

        // Nada é apagado de verdade, então nenhuma exclusão pode cascatear.
        foreach (var chave in modelBuilder.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            chave.DeleteBehavior = DeleteBehavior.Restrict;
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(30);
    }
}
