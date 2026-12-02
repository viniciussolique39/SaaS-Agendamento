namespace AgendamentoLocal.Mobile.ViewModels.Infra;

/// <summary>Separa os ViewModels do Shell do MAUI (testáveis sem telas).</summary>
public interface INavegacao
{
    Task IrParaAsync(string rota, Guid? id = null);

    Task VoltarAsync();
}
