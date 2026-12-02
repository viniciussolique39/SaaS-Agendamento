using AgendamentoLocal.Shared.Entidades;

namespace AgendamentoLocal.Shared.Disponibilidade;

/// <summary>
/// Horários livres = expediente − intervalo de almoço − bloqueios − agendamentos, fatiados pela duração do serviço.
/// Fica no Shared para o app calcular offline exatamente como o servidor.
/// </summary>
public static class CalculadoraDisponibilidade
{
    public static List<Intervalo> HorariosLivres(
        DateOnly data, TimeSpan duracao, IEnumerable<HorarioTrabalho> expediente,
        IEnumerable<Intervalo> ocupados, TimeZoneInfo fuso, DateTime? agoraUtc = null)
    {
        var livres = Subtrair(JanelasDeTrabalho(data, expediente, fuso), ocupados);

        return [.. livres
            .SelectMany(janela => Fatiar(janela, duracao))
            .Where(horario => agoraUtc is null || horario.Inicio >= agoraUtc)];
    }

    public static bool CabeNoExpediente(
        Intervalo pedido, IEnumerable<HorarioTrabalho> expediente, IEnumerable<Intervalo> ocupados, TimeZoneInfo fuso)
    {
        var data = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(pedido.Inicio, fuso));

        return Subtrair(JanelasDeTrabalho(data, expediente, fuso), ocupados).Any(janela => janela.Contem(pedido));
    }

    public static List<Intervalo> JanelasDeTrabalho(DateOnly data, IEnumerable<HorarioTrabalho> expediente, TimeZoneInfo fuso) =>
    [
        .. expediente
            .Where(h => h.DiaSemana == data.DayOfWeek)
            .SelectMany(h => DividirPeloIntervalo(h))
            .Select(faixa => new Intervalo(ParaUtc(data, faixa.Inicio, fuso), ParaUtc(data, faixa.Fim, fuso)))
            .Where(janela => janela.Fim > janela.Inicio)
            .OrderBy(janela => janela.Inicio)
    ];

    public static List<Intervalo> Subtrair(IEnumerable<Intervalo> janelas, IEnumerable<Intervalo> ocupados)
    {
        var restantes = janelas.ToList();

        foreach (var ocupado in ocupados)
            restantes = [.. restantes.SelectMany(janela => Recortar(janela, ocupado))];

        return restantes;
    }

    static IEnumerable<Intervalo> Recortar(Intervalo janela, Intervalo ocupado)
    {
        if (!janela.Sobrepoe(ocupado))
        {
            yield return janela;
            yield break;
        }

        if (ocupado.Inicio > janela.Inicio)
            yield return janela with { Fim = ocupado.Inicio };

        if (ocupado.Fim < janela.Fim)
            yield return janela with { Inicio = ocupado.Fim };
    }

    static IEnumerable<Intervalo> Fatiar(Intervalo janela, TimeSpan duracao)
    {
        for (var inicio = janela.Inicio; inicio + duracao <= janela.Fim; inicio += duracao)
            yield return new Intervalo(inicio, inicio + duracao);
    }

    static IEnumerable<(TimeOnly Inicio, TimeOnly Fim)> DividirPeloIntervalo(HorarioTrabalho h) =>
        h is { IntervaloInicio: { } pausa, IntervaloFim: { } volta } && pausa > h.Inicio && volta < h.Fim
            ? [(h.Inicio, pausa), (volta, h.Fim)]
            : [(h.Inicio, h.Fim)];

    static DateTime ParaUtc(DateOnly data, TimeOnly hora, TimeZoneInfo fuso) =>
        TimeZoneInfo.ConvertTimeToUtc(data.ToDateTime(hora, DateTimeKind.Unspecified), fuso);
}
