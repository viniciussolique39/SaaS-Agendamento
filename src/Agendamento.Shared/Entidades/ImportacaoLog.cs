namespace AgendamentoLocal.Shared.Entidades;

public class ImportacaoLog
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public required string Arquivo { get; set; }
    public Guid UsuarioId { get; set; }
    public DateTime Data { get; set; }
    public int Importadas { get; set; }
    public int Duplicadas { get; set; }
    public int ComErro { get; set; }
}
