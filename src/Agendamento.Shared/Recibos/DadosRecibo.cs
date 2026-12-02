using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Recibos;

public sealed record DadosRecibo(
    string Negocio, string? TelefoneNegocio, string? EnderecoNegocio,
    long? Numero, DateTime EmitidoEmLocal, string Cliente, string? Profissional,
    List<LinhaRecibo> Itens, decimal Subtotal, decimal Desconto, decimal Total,
    List<(FormaPagamento Forma, decimal Valor)> Pagamentos);
