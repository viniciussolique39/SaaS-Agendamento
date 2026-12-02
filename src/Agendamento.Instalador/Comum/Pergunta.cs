namespace AgendamentoLocal.Instalacao;

public static class Pergunta
{
    /// <summary>Pergunta sim/não. No modo silencioso devolve o padrão sem perguntar.</summary>
    public static bool SimOuNao(string texto, bool padrao, bool silencioso)
    {
        if (silencioso)
            return padrao;

        Console.Write($"{texto} {(padrao ? "[S/n]" : "[s/N]")} ");
        var resposta = Console.ReadLine()?.Trim().ToUpperInvariant();

        return string.IsNullOrEmpty(resposta) ? padrao : resposta.StartsWith('S');
    }

    public static void AguardarEnter(bool silencioso)
    {
        if (silencioso)
            return;

        Console.WriteLine("\nPressione Enter para fechar.");
        Console.ReadLine();
    }
}
