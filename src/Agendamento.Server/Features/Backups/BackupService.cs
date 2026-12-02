using System.Text.RegularExpressions;
using AgendamentoLocal.Server.Auditoria;
using AgendamentoLocal.Server.Configuracao;
using AgendamentoLocal.Server.Dados;
using Microsoft.Data.Sqlite;

namespace AgendamentoLocal.Server.Features.Backups;

/// <summary>Cópia do SQLite pela API de backup online: funciona com o sistema em uso, sem parar o serviço.</summary>
public sealed partial class BackupService(
    Caminhos caminhos, OpcoesAgendamento opcoes, AgendamentoDbContext db, RegistradorAuditoria auditoria, TimeProvider relogio, ILogger<BackupService> logger)
{
    const string Prefixo = "agendamento-";

    public List<BackupDto> Listar() =>
        [.. new DirectoryInfo(caminhos.Backups).EnumerateFiles($"{Prefixo}*.db")
            .OrderByDescending(f => f.CreationTimeUtc)
            .Select(f => new BackupDto(f.Name, f.CreationTimeUtc, f.Length))];

    public async Task<BackupDto> CriarAsync(string? sufixo = null)
    {
        var arquivo = $"{Prefixo}{relogio.GetLocalNow():yyyyMMdd-HHmmss}{(sufixo is null ? "" : $"-{sufixo}")}.db";
        var destino = Path.Combine(caminhos.Backups, arquivo);

        using (var origem = new SqliteConnection(caminhos.ConexaoBanco))
        using (var copia = new SqliteConnection($"Data Source={destino};Pooling=False"))
        {
            origem.Open();
            origem.BackupDatabase(copia);
        }

        RemoverAntigos();
        await auditoria.RegistrarAsync(AcaoAuditoria.Backup, "Backup", null, new { Arquivo = arquivo });
        logger.LogInformation("Backup criado: {Arquivo}.", arquivo);

        return new BackupDto(arquivo, relogio.GetUtcNow().UtcDateTime, new FileInfo(destino).Length);
    }

    public async Task<Resultado<string>> RestaurarAsync(string arquivo)
    {
        if (!NomeValido().IsMatch(arquivo) || !File.Exists(Path.Combine(caminhos.Backups, arquivo)))
            return Erro.NaoEncontrado("Backup não encontrado.");

        // Guarda o estado atual antes, para a restauração também poder ser desfeita.
        await CriarAsync("antes-de-restaurar");

        using (var origem = new SqliteConnection($"Data Source={Path.Combine(caminhos.Backups, arquivo)};Mode=ReadOnly;Pooling=False"))
        using (var banco = new SqliteConnection(caminhos.ConexaoBanco))
        {
            origem.Open();
            banco.Open();
            origem.BackupDatabase(banco);
        }

        SqliteConnection.ClearAllPools();
        await db.Database.MigrateAsync();
        await auditoria.RegistrarAsync(AcaoAuditoria.Backup, "Restauracao", null, new { Arquivo = arquivo });
        logger.LogWarning("Banco restaurado a partir do backup {Arquivo}.", arquivo);

        return arquivo;
    }

    public bool FezBackupHoje() =>
        Listar().Any(b => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(b.CriadoEm, relogio.LocalTimeZone)) == DateOnly.FromDateTime(relogio.GetLocalNow().DateTime));

    void RemoverAntigos()
    {
        foreach (var antigo in new DirectoryInfo(caminhos.Backups).EnumerateFiles($"{Prefixo}*.db").OrderByDescending(f => f.Name).Skip(opcoes.BackupsMantidos))
            antigo.Delete();
    }

    [GeneratedRegex(@"^agendamento-\d{8}-\d{6}(-[a-z-]+)?\.db$")]
    private static partial Regex NomeValido();
}
