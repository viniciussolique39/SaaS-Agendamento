using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Mobile.Servicos;
using AgendamentoLocal.Tests.Infra;

namespace AgendamentoLocal.Tests.Mobile;

/// <summary>Banco local do app num arquivo temporário, já com um profissional (9h–18h, almoço 12h–13h), um serviço e um cliente "sincronizados".</summary>
public sealed class AppDeTeste : IDisposable
{
    static readonly TimeZoneInfo _fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Campo_Grande");

    readonly string _arquivo = Path.Combine(Path.GetTempPath(), $"app-{Guid.NewGuid():N}.db");

    public RelogioFixo Relogio { get; } = new();
    public SessaoLocal Sessao { get; } = new() { UsuarioId = Guid.NewGuid(), UsuarioNome = "Celular da recepção", DispositivoId = Guid.NewGuid() };
    public FabricaBanco Fabrica { get; }
    public Servico Servico { get; } = new() { Nome = "Corte", Preco = 50m, DuracaoMinutos = 30 };
    public Profissional Profissional { get; } = new() { Nome = "Rafael" };
    public Cliente Cliente { get; } = new() { Nome = "Maria" };

    public DateOnly Dia => DateOnly.FromDateTime(Relogio.Agora).AddDays(7);

    public AppDeTeste(bool popular = true)
    {
        Fabrica = new FabricaBanco(_arquivo, Sessao, Relogio);
        Fabrica.InicializarAsync().GetAwaiter().GetResult();

        if (popular)
            PopularComoSeViesseDoServidor();
    }

    public CatalogoLocal Catalogo => new(Fabrica, Sessao);
    public AgendamentosLocais Agendamentos => new(Fabrica, Catalogo, Sessao, Relogio);

    public DateTime Hora(int hora, int minuto = 0) => TimeZoneInfo.ConvertTimeToUtc(Dia.ToDateTime(new TimeOnly(hora, minuto)), _fuso);

    public StatusSincronizacao StatusDe<T>(Guid id) where T : EntidadeSincronizavel
    {
        using var banco = Fabrica.Criar();
        var entidade = banco.Set<T>().IgnoreQueryFilters().Single(e => e.Id == id);

        return banco.Entry(entidade).Property<StatusSincronizacao>(BancoLocal.CampoStatus).CurrentValue;
    }

    void PopularComoSeViesseDoServidor()
    {
        using var banco = Fabrica.Criar();
        banco.AplicandoDoServidor = true;
        banco.AddRange(Servico, Profissional, Cliente, new ProfissionalServico { ProfissionalId = Profissional.Id, ServicoId = Servico.Id });
        banco.AddRange(Enum.GetValues<DayOfWeek>().Select(dia => new HorarioTrabalho
        {
            ProfissionalId = Profissional.Id,
            DiaSemana = dia,
            Inicio = new(9, 0),
            Fim = new(18, 0),
            IntervaloInicio = new(12, 0),
            IntervaloFim = new(13, 0)
        }));
        banco.SaveChanges();
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(_arquivo);
    }
}
