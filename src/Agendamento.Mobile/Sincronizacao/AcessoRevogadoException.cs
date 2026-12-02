namespace AgendamentoLocal.Mobile.Sincronizacao;

/// <summary>O servidor recusou o token: o aparelho foi bloqueado ou removido no portal.</summary>
public sealed class AcessoRevogadoException() : Exception("Este aparelho foi bloqueado ou removido no portal. Peça ao administrador para pareá-lo de novo.");
