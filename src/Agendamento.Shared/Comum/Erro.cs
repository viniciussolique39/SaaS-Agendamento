namespace AgendamentoLocal.Shared.Comum;

public sealed record Erro(TipoErro Tipo, string Mensagem)
{
    public static Erro Validacao(string mensagem) => new(TipoErro.Validacao, mensagem);

    public static Erro NaoEncontrado(string mensagem) => new(TipoErro.NaoEncontrado, mensagem);

    public static Erro Conflito(string mensagem) => new(TipoErro.Conflito, mensagem);

    public static Erro Proibido(string mensagem) => new(TipoErro.Proibido, mensagem);
}
