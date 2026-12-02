using AgendamentoLocal.Mobile.ViewModels.Infra;
using AgendamentoLocal.Shared.Contratos.Clientes;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Mobile.ViewModels.Clientes;

public sealed record VisitaItem(string Quando, string Descricao, string Valor, string Status, string CorStatus)
{
    public static VisitaItem De(VisitaCliente v, TimeZoneInfo fuso) => new(
        TimeZoneInfo.ConvertTimeFromUtc(v.Inicio, fuso).ToString("dd/MM/yyyy HH:mm"),
        $"{v.Servicos} com {v.Profissional}",
        $"{FormatoBrasil.Moeda(v.Valor)}{(v.FormasPagamento is { } f ? $" · {f}" : "")}",
        RegrasAgendamento.Descrever(v.Status),
        CoresStatus.Fundo(v.Status));
}
