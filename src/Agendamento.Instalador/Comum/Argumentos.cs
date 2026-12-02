namespace AgendamentoLocal.Instalacao;

public sealed record Argumentos(bool Silencioso, bool RemoverDados)
{
    public static Argumentos Ler(string[] args) => new(
        Tem(args, "silent") || Tem(args, "s"),
        Tem(args, "removerdados"));

    static bool Tem(string[] args, string nome) =>
        args.Any(a => a.TrimStart('/', '-').Equals(nome, StringComparison.OrdinalIgnoreCase));
}
