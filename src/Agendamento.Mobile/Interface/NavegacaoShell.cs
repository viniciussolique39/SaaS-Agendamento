using AgendamentoLocal.Mobile.ViewModels.Infra;

namespace AgendamentoLocal.Mobile.Interface;

public sealed class NavegacaoShell : INavegacao
{
    public Task IrParaAsync(string rota, Guid? id = null) =>
        Shell.Current.GoToAsync(id is { } valor ? $"{rota}?id={valor}" : rota);

    public Task VoltarAsync() => Shell.Current.GoToAsync("..");
}
