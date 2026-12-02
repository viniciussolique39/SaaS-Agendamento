namespace AgendamentoLocal.Server.Features.Backups;

public sealed record BackupDto(string Arquivo, DateTime CriadoEm, long TamanhoBytes);
