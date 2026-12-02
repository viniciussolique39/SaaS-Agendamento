using AgendamentoLocal.Shared.Entidades;

namespace AgendamentoLocal.Shared.Sincronizacao;

/// <summary>
/// Entidades que vão e voltam entre app e servidor, na ordem de dependência: quem é referenciado vem antes
/// (cliente antes do agendamento, comanda antes do pagamento), para um lote nunca chegar "de trás para frente".
/// </summary>
public static class EntidadesSync
{
    public static readonly IReadOnlyList<Type> EmOrdem =
    [
        typeof(Servico), typeof(Profissional), typeof(ProfissionalServico), typeof(HorarioTrabalho), typeof(Bloqueio), typeof(Produto),
        typeof(Cliente), typeof(ClienteObservacao), typeof(Recorrencia), typeof(Agendamento), typeof(AgendamentoServico), typeof(ListaEspera),
        typeof(Comanda), typeof(ComandaItem), typeof(Pagamento), typeof(Recibo)
    ];

    // Cadastros que só Administrador ou Recepção podem alterar pelo app.
    public static readonly IReadOnlySet<Type> SoGestao =
        new HashSet<Type> { typeof(Servico), typeof(Profissional), typeof(ProfissionalServico), typeof(HorarioTrabalho), typeof(Bloqueio), typeof(Produto) };

    static readonly Dictionary<string, Type> _porNome = EmOrdem.ToDictionary(t => t.Name);

    public static Type? Tipo(string nome) => _porNome.GetValueOrDefault(nome);

    public static int Ordem(string nome) => _porNome.TryGetValue(nome, out var tipo) ? EmOrdem.ToList().IndexOf(tipo) : int.MaxValue;
}
