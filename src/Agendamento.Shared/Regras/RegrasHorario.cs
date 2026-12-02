using AgendamentoLocal.Shared.Contratos.Horarios;

namespace AgendamentoLocal.Shared.Regras;

public static class RegrasHorario
{
    /// <summary>Devolve a mensagem de erro ou null quando o expediente é válido.</summary>
    public static string? Validar(SalvarHorarioTrabalho h)
    {
        if (h.Fim <= h.Inicio)
            return "O fim do expediente deve ser depois do início.";

        if (h.IntervaloInicio is null != h.IntervaloFim is null)
            return "Informe o início e o fim do intervalo, ou deixe os dois em branco.";

        if (h is { IntervaloInicio: { } pausa, IntervaloFim: { } volta } && (volta <= pausa || pausa <= h.Inicio || volta >= h.Fim))
            return "O intervalo precisa estar dentro do expediente.";

        return null;
    }

    public static bool Sobrepoe(SalvarHorarioTrabalho novo, Entidades.HorarioTrabalho existente) =>
        novo.DiaSemana == existente.DiaSemana && novo.Inicio < existente.Fim && existente.Inicio < novo.Fim;
}
