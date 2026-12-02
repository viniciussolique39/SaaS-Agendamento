namespace AgendamentoLocal.Mobile.Dados;

/// <summary>Cópia local do banco do servidor: o app lê e grava só aqui, com ou sem rede.</summary>
public sealed class BancoLocal(DbContextOptions<BancoLocal> opcoes, SessaoLocal sessao, TimeProvider relogio) : DbContext(opcoes)
{
    public const string CampoStatus = "SyncStatus";

    public DbSet<Negocio> Negocios => Set<Negocio>();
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
    public DbSet<EstadoLocal> Estado => Set<EstadoLocal>();

    // Durante o pull os dados vêm prontos do servidor: não são carimbados nem marcados como pendentes.
    public bool AplicandoDoServidor { get; set; }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        PrepararGravacao();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        PrepararGravacao();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    void PrepararGravacao()
    {
        if (!AplicandoDoServidor)
            GravacaoLocal.Preparar(ChangeTracker, sessao, relogio.GetUtcNow().UtcDateTime);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) => ModeloLocal.Configurar(modelBuilder);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
}
