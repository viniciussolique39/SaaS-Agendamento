namespace AgendamentoLocal.Shared.Disponibilidade;

/// <summary>Período [Inicio, Fim) em UTC.</summary>
public readonly record struct Intervalo(DateTime Inicio, DateTime Fim)
{
    public TimeSpan Duracao => Fim - Inicio;

    public bool Sobrepoe(Intervalo outro) => Inicio < outro.Fim && outro.Inicio < Fim;

    public bool Contem(Intervalo outro) => Inicio <= outro.Inicio && outro.Fim <= Fim;
}
