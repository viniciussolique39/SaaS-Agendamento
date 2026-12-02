using System.Text;
using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Shared.Contratos.Auditoria;

namespace AgendamentoLocal.Server.Features.AuditoriaConsulta;

/// <summary>Consulta e exportação do AuditLog. Só leitura: nenhuma tela altera ou apaga auditoria.</summary>
public sealed class AuditoriaService(AgendamentoDbContext db)
{
    public const int TamanhoPagina = 50;

    public async Task<PaginaAuditoria> ListarAsync(FiltroAuditoria filtro, int pagina)
    {
        var consulta = Filtrar(filtro);
        pagina = Math.Max(1, pagina);

        var itens = await consulta.OrderByDescending(a => a.DataHora).Skip((pagina - 1) * TamanhoPagina).Take(TamanhoPagina).ToListAsync();

        return new PaginaAuditoria(await consulta.CountAsync(), pagina, TamanhoPagina, [.. itens.Select(ParaDto)]);
    }

    public async Task<string> ExportarCsvAsync(FiltroAuditoria filtro)
    {
        var csv = new StringBuilder("DataHoraUtc;Usuario;Dispositivo;Origem;Entidade;Registro;Acao;Antes;Depois;IP\n");

        await foreach (var a in Filtrar(filtro).OrderBy(a => a.DataHora).AsAsyncEnumerable())
            csv.AppendLine(string.Join(';', new[] { a.DataHora.ToString("O"), a.UsuarioNome, a.DispositivoId?.ToString(), a.Origem.ToString(), a.Entidade, a.RegistroId, a.Acao.ToString(), a.Antes, a.Depois, a.Ip }.Select(Escapar)));

        return csv.ToString();
    }

    public async Task<List<string>> EntidadesAsync() => await db.AuditLogs.Select(a => a.Entidade).Distinct().OrderBy(e => e).ToListAsync();

    IQueryable<AuditLog> Filtrar(FiltroAuditoria f)
    {
        var consulta = db.AuditLogs.AsNoTracking();

        if (f.De is { } de) consulta = consulta.Where(a => a.DataHora >= de);
        if (f.Ate is { } ate) consulta = consulta.Where(a => a.DataHora < ate);
        if (!string.IsNullOrWhiteSpace(f.Usuario)) consulta = consulta.Where(a => a.UsuarioNome != null && EF.Functions.Like(a.UsuarioNome, $"%{f.Usuario}%"));
        if (f.DispositivoId is { } dispositivo) consulta = consulta.Where(a => a.DispositivoId == dispositivo);
        if (!string.IsNullOrWhiteSpace(f.Entidade)) consulta = consulta.Where(a => a.Entidade == f.Entidade);
        if (Enum.TryParse<AcaoAuditoria>(f.Acao, out var acao)) consulta = consulta.Where(a => a.Acao == acao);

        return consulta;
    }

    static AuditLogDto ParaDto(AuditLog a) =>
        new(a.Id, a.DataHora, a.UsuarioNome, a.DispositivoId, a.Origem.ToString(), a.Entidade, a.RegistroId, a.Acao.ToString(), a.Antes, a.Depois, a.Ip);

    // Excel em português usa ";" como separador; aspas e quebras de linha precisam ir entre aspas.
    static string Escapar(string? valor) =>
        valor is null ? "" : valor.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? $"\"{valor.Replace("\"", "\"\"")}\"" : valor;
}
