namespace AgendamentoLocal.Shared.Contratos.Sync;

/// <summary>Resposta UDP do servidor quando o app procura por ele na rede Wi-Fi.</summary>
public sealed record RespostaDescoberta(string Servidor, Guid ServerId, string Negocio, int Porta)
{
    public const string Pergunta = "AGENDAMENTO_DESCOBRIR";
}
