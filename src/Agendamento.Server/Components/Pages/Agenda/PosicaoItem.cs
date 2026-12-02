namespace AgendamentoLocal.Server.Components.Pages.Agenda;

/// <summary>Distribui agendamentos sobrepostos lado a lado (encaixes e conflitos ficam visíveis).</summary>
public static class PosicaoItem
{
    public static Dictionary<Guid, (int Faixa, int Faixas)> Distribuir(IEnumerable<(Guid Id, DateTime Inicio, DateTime Fim)> itens)
    {
        var resultado = new Dictionary<Guid, (int, int)>();
        var grupo = new List<(Guid Id, DateTime Fim, int Faixa)>();
        var fimDoGrupo = DateTime.MinValue;

        foreach (var item in itens.OrderBy(i => i.Inicio))
        {
            if (item.Inicio >= fimDoGrupo)
                FecharGrupo(grupo, resultado);

            var faixa = Enumerable.Range(0, grupo.Count + 1).First(f => grupo.All(g => g.Faixa != f || g.Fim <= item.Inicio));
            grupo.Add((item.Id, item.Fim, faixa));
            fimDoGrupo = item.Fim > fimDoGrupo ? item.Fim : fimDoGrupo;
        }

        FecharGrupo(grupo, resultado);
        return resultado;
    }

    static void FecharGrupo(List<(Guid Id, DateTime Fim, int Faixa)> grupo, Dictionary<Guid, (int, int)> resultado)
    {
        var faixas = grupo.Count == 0 ? 1 : grupo.Max(g => g.Faixa) + 1;

        foreach (var item in grupo)
            resultado[item.Id] = (item.Faixa, faixas);

        grupo.Clear();
    }
}
