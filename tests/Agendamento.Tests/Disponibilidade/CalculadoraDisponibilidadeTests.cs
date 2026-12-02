using AgendamentoLocal.Shared.Disponibilidade;

namespace AgendamentoLocal.Tests.Disponibilidade;

public sealed class CalculadoraDisponibilidadeTests
{
    // Campo Grande é UTC-4 o ano todo: 09:00 local = 13:00 UTC.
    static readonly TimeZoneInfo _fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Campo_Grande");
    static readonly DateOnly _quarta = new(2026, 12, 2);
    static readonly TimeSpan _meiaHora = TimeSpan.FromMinutes(30);

    [Fact]
    public void ExpedienteSimples_FatiaPelaDuracaoDoServico()
    {
        var livres = Calcular([Expediente(9, 12)], []);

        Assert.Equal(6, livres.Count);
        Assert.Equal(Utc(13, 0), livres[0].Inicio);
        Assert.Equal(Utc(15, 30), livres[^1].Inicio);
    }

    [Fact]
    public void IntervaloDeAlmoco_NaoGeraHorarios()
    {
        var livres = Calcular([Expediente(9, 14, almoco: (12, 13))], []);

        Assert.DoesNotContain(livres, h => h.Inicio >= Utc(16, 0) && h.Inicio < Utc(17, 0));
        Assert.Equal(8, livres.Count);
    }

    [Fact]
    public void Agendamento_RemoveOHorarioEReabreLogoDepois()
    {
        var ocupado = new Intervalo(Utc(14, 0), Utc(14, 20));

        var livres = Calcular([Expediente(9, 12)], [ocupado]);

        Assert.DoesNotContain(livres, h => h.Sobrepoe(ocupado));
        Assert.Contains(livres, h => h.Inicio == Utc(14, 20));
    }

    [Fact]
    public void BloqueioDoDiaInteiro_NaoSobraNada()
    {
        var feriado = new Intervalo(Utc(4, 0), Utc(4, 0).AddDays(1));

        Assert.Empty(Calcular([Expediente(9, 18)], [feriado]));
    }

    [Fact]
    public void DiaSemExpediente_NaoTemHorarios()
    {
        var domingo = new HorarioTrabalho { DiaSemana = DayOfWeek.Sunday, Inicio = new(9, 0), Fim = new(12, 0) };

        Assert.Empty(Calcular([domingo], []));
    }

    [Fact]
    public void ServicoMaiorQueAJanela_NaoCabe()
    {
        var livres = CalculadoraDisponibilidade.HorariosLivres(_quarta, TimeSpan.FromHours(2), [Expediente(9, 10)], [], _fuso);

        Assert.Empty(livres);
    }

    [Fact]
    public void HorariosQueJaPassaram_SaoIgnorados()
    {
        var livres = CalculadoraDisponibilidade.HorariosLivres(_quarta, _meiaHora, [Expediente(9, 12)], [], _fuso, agoraUtc: Utc(14, 10));

        Assert.Equal(Utc(14, 30), livres[0].Inicio);
    }

    [Fact]
    public void CabeNoExpediente_RecusaHorarioSobrepostoOuForaDoTurno()
    {
        HorarioTrabalho[] expediente = [Expediente(9, 12)];
        Intervalo[] ocupados = [new(Utc(14, 0), Utc(14, 30))];

        Assert.True(CalculadoraDisponibilidade.CabeNoExpediente(new(Utc(14, 30), Utc(15, 0)), expediente, ocupados, _fuso));
        Assert.False(CalculadoraDisponibilidade.CabeNoExpediente(new(Utc(14, 15), Utc(14, 45)), expediente, ocupados, _fuso));
        Assert.False(CalculadoraDisponibilidade.CabeNoExpediente(new(Utc(15, 45), Utc(16, 15)), expediente, ocupados, _fuso));
    }

    static List<Intervalo> Calcular(HorarioTrabalho[] expediente, Intervalo[] ocupados) =>
        CalculadoraDisponibilidade.HorariosLivres(_quarta, _meiaHora, expediente, ocupados, _fuso);

    static HorarioTrabalho Expediente(int inicio, int fim, (int Inicio, int Fim)? almoco = null) => new()
    {
        DiaSemana = DayOfWeek.Wednesday,
        Inicio = new(inicio, 0),
        Fim = new(fim, 0),
        IntervaloInicio = almoco is { } a ? new(a.Inicio, 0) : null,
        IntervaloFim = almoco is { } b ? new(b.Fim, 0) : null
    };

    static DateTime Utc(int hora, int minuto) => new(2026, 12, 2, hora, minuto, 0, DateTimeKind.Utc);
}
