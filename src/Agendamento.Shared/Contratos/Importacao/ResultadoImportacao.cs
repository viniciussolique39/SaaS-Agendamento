namespace AgendamentoLocal.Shared.Contratos.Importacao;

public sealed record ResultadoImportacao(int Importadas, int Duplicadas, List<ErroImportacao> Erros);
