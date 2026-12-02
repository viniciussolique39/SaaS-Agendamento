namespace AgendamentoLocal.Mobile.Dados;

/// <summary>Pares chave/valor do app: servidor pareado, última versão recebida, usuário do dispositivo...</summary>
public class EstadoLocal
{
    public required string Chave { get; set; }
    public string? Valor { get; set; }
}
