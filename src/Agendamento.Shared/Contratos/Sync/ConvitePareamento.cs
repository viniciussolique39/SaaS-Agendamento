namespace AgendamentoLocal.Shared.Contratos.Sync;

/// <summary>Conteúdo do QR Code gerado no portal: onde está o servidor e o código de uso único.</summary>
public sealed record ConvitePareamento(string Url, string Codigo, Guid ServerId);
