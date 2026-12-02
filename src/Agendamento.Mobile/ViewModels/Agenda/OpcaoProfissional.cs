namespace AgendamentoLocal.Mobile.ViewModels.Agenda;

/// <summary>Opção do filtro de profissional; Id nulo é "Todos".</summary>
public sealed record OpcaoProfissional(Guid? Id, string Nome)
{
    public override string ToString() => Nome;
}
