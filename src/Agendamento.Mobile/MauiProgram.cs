using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Mobile.Interface;
using AgendamentoLocal.Mobile.Servicos;
using AgendamentoLocal.Mobile.ViewModels.Agenda;
using AgendamentoLocal.Mobile.ViewModels.Clientes;
using AgendamentoLocal.Mobile.ViewModels.Infra;
using AgendamentoLocal.Mobile.Views;

namespace AgendamentoLocal.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        RegistrarDados(builder.Services);
        RegistrarTelas(builder.Services);

        return builder.Build();
    }

    static void RegistrarDados(IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<SessaoLocal>();
        services.AddSingleton(p => new FabricaBanco(
            Path.Combine(FileSystem.AppDataDirectory, "agendamento.db"), p.GetRequiredService<SessaoLocal>(), p.GetRequiredService<TimeProvider>()));
        services.AddSingleton<CatalogoLocal>();
        services.AddSingleton<AgendaLocal>();
        services.AddSingleton<AgendamentosLocais>();
        services.AddSingleton<PagamentosLocais>();
        services.AddSingleton<ClientesLocais>();
        services.AddSingleton<HistoricoClienteLocal>();
        services.AddSingleton<INavegacao, NavegacaoShell>();
        services.AddSingleton<IDialogos, DialogosShell>();
    }

    static void RegistrarTelas(IServiceCollection services)
    {
        services.AddTransient<AgendaViewModel>().AddTransient<AgendaPage>();
        services.AddTransient<NovoAgendamentoViewModel>().AddTransient<NovoAgendamentoPage>();
        services.AddTransient<DetalhesAgendamentoViewModel>().AddTransient<DetalhesAgendamentoPage>();
        services.AddTransient<ClientesViewModel>().AddTransient<ClientesPage>();
        services.AddTransient<ClienteFormularioViewModel>().AddTransient<ClienteFormularioPage>();
        services.AddTransient<HistoricoClienteViewModel>().AddTransient<HistoricoClientePage>();
    }
}
