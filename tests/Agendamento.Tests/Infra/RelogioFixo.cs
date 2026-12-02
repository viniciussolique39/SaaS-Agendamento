namespace AgendamentoLocal.Tests.Infra;

public sealed class RelogioFixo : TimeProvider
{
    DateTimeOffset _agora = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    public DateTime Agora => _agora.UtcDateTime;

    public override DateTimeOffset GetUtcNow() => _agora;

    public void Avancar(TimeSpan tempo) => _agora += tempo;
}
