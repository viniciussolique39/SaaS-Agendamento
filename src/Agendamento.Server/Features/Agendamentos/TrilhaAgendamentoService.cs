using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Clientes;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Contratos.Clientes;

namespace AgendamentoLocal.Server.Features.Agendamentos;

/// <summary>Conta a história do agendamento a partir do AuditLog: criação, remarcações, status e pagamentos.</summary>
public sealed class TrilhaAgendamentoService(AgendamentoDbContext db, FusoHorarioNegocio fusoNegocio)
{
    public async Task<List<EventoAgendamento>> ObterAsync(Guid agendamentoId)
    {
        var fuso = await fusoNegocio.ObterAsync();
        var ids = await IdsRelacionadosAsync(agendamentoId);

        var registros = await db.AuditLogs.AsNoTracking()
            .Where(a => a.RegistroId != null && ids.Contains(a.RegistroId))
            .OrderBy(a => a.DataHora)
            .ToListAsync();

        return [.. registros.SelectMany(r => Descrever(r, fuso).Select(texto => new EventoAgendamento(r.DataHora, r.UsuarioNome, texto)))];
    }

    async Task<List<string>> IdsRelacionadosAsync(Guid agendamentoId)
    {
        var comandas = await db.Comandas.IgnoreQueryFilters().Where(c => c.AgendamentoId == agendamentoId).Select(c => c.Id).ToListAsync();
        var pagamentos = await db.Pagamentos.IgnoreQueryFilters().Where(p => comandas.Contains(p.ComandaId)).Select(p => p.Id).ToListAsync();

        return [agendamentoId.ToString(), .. pagamentos.Select(id => id.ToString())];
    }

    static IEnumerable<string> Descrever(AuditLog registro, TimeZoneInfo fuso) => (registro.Entidade, registro.Acao) switch
    {
        (nameof(Pagamento), AcaoAuditoria.Criou) => [DescreverPagamento(registro)],
        (nameof(Pagamento), _) => [],
        (_, AcaoAuditoria.Criou) => ["Agendamento criado"],
        (_, AcaoAuditoria.Excluiu) => ["Agendamento excluído"],
        (_, AcaoAuditoria.Restaurou) => ["Agendamento restaurado"],
        _ => DescreverAlteracao(registro, fuso)
    };

    static IEnumerable<string> DescreverAlteracao(AuditLog registro, TimeZoneInfo fuso)
    {
        var campos = AlteracoesAuditoria.Expandir(registro).ToDictionary(a => a.Campo);

        if (campos.TryGetValue(nameof(Agendamento.Inicio), out var inicio))
            yield return $"Remarcado de {Hora(inicio.Antes, fuso)} para {Hora(inicio.Depois, fuso)}";

        if (campos.TryGetValue(nameof(Agendamento.Status), out var status))
            yield return DescreverStatus(status, campos);
    }

    static string DescreverStatus(AlteracaoCadastro status, Dictionary<string, AlteracaoCadastro> campos)
    {
        var texto = $"Status: {Status(status.Antes)} → {Status(status.Depois)}";

        return campos.TryGetValue(nameof(Agendamento.MotivoCancelamento), out var motivo) ? $"{texto} (motivo: {motivo.Depois})" : texto;
    }

    static string DescreverPagamento(AuditLog registro)
    {
        var dados = AlteracoesAuditoria.Expandir(registro).ToDictionary(a => a.Campo, a => a.Depois);
        var valor = decimal.TryParse(dados.GetValueOrDefault(nameof(Pagamento.Valor)), System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0;
        var forma = Enum.TryParse<FormaPagamento>(dados.GetValueOrDefault(nameof(Pagamento.Forma)), out var f) ? FormatoBrasil.Forma(f) : "";

        return $"Pagamento de {FormatoBrasil.Moeda(valor)} ({forma})";
    }

    static string Hora(string? utc, TimeZoneInfo fuso) =>
        DateTime.TryParse(utc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var data)
            ? FormatoBrasil.DataHora(data, fuso)
            : utc ?? "";

    static string Status(string? valor) =>
        Enum.TryParse<StatusAgendamento>(valor, out var status) ? Shared.Regras.RegrasAgendamento.Descrever(status) : valor ?? "";
}
