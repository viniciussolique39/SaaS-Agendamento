using AgendamentoLocal.Shared.Entidades.Base;

namespace AgendamentoLocal.Shared.Entidades;

public class Negocio : EntidadeRastreavel
{
    public required string Nome { get; set; }
    public string? Telefone { get; set; }
    public string? Endereco { get; set; }
    public string FusoHorario { get; set; } = "America/Campo_Grande";

    // Identifica este servidor; o app só sincroniza com o servidor em que foi pareado.
    public Guid ServerId { get; set; } = Guid.NewGuid();

    public int IntervaloSincronizacaoMinutos { get; set; } = 5;
}
