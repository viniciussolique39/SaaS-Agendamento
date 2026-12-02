namespace AgendamentoLocal.Shared.Contratos.Importacao;

/// <summary>O que a tela mostra antes de importar: colunas da planilha, amostra e o mapeamento sugerido (campo → índice da coluna).</summary>
public sealed record PreviaImportacao(Guid Id, string Arquivo, List<string> Colunas, List<List<string>> Amostra, int TotalLinhas, Dictionary<string, int?> Mapeamento);
