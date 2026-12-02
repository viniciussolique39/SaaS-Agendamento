namespace AgendamentoLocal.Shared.Contratos.Importacao;

/// <summary>Linha conforme numerada na planilha (a 1 é o cabeçalho).</summary>
public sealed record ErroImportacao(int Linha, string Mensagem);
