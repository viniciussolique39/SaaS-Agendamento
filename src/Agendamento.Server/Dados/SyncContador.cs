namespace AgendamentoLocal.Server.Dados;

/// <summary>Contador global de versões (linha única). O app pede ao servidor "tudo depois da versão N".</summary>
public class SyncContador
{
    public const int IdUnico = 1;

    public int Id { get; set; }
    public long Valor { get; set; }
}
