using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Mobile.Interface;
using AgendamentoLocal.Mobile.Servicos;
using AgendamentoLocal.Mobile.Sincronizacao;
using AgendamentoLocal.Mobile.ViewModels.Agenda;
using AgendamentoLocal.Mobile.ViewModels.Clientes;
using AgendamentoLocal.Mobile.ViewModels.Comandas;
using AgendamentoLocal.Mobile.ViewModels.Infra;
using AgendamentoLocal.Mobile.ViewModels.ListaEspera;
using AgendamentoLocal.Mobile.ViewModels.Sincronizacao;
using AgendamentoLocal.Mobile.Views;
using ZXing.Net.Maui.Controls;

namespace AgendamentoLocal.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>().UseBarcodeReader();

        RegistrarDados(builder.Services);
        RegistrarSincronizacao(builder.Services);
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
        services.AddSingleton<ComandasLocais>();
        services.AddSingleton<CatalogoProdutos>();
        services.AddSingleton<ListaEsperaLocal>();
        services.AddSingleton<RecorrenciaLocal>();
        services.AddSingleton<ICompartilhamento, CompartilhamentoAndroid>();
        services.AddSingleton<INavegacao, NavegacaoShell>();
        services.AddSingleton<IDialogos, DialogosShell>();
    }

    static void RegistrarSincronizacao(IServiceCollection services)
    {
        services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(30) });
        services.AddSingleton<ApiServidor>();
        services.AddSingleton<IBloqueioMulticast, BloqueioMulticastAndroid>();
        services.AddSingleton<DescobertaServidor>();
        services.AddSingleton<ICofre, CofreSeguro>();
        services.AddSingleton<EstadoSincronizacao>();
        services.AddSingleton<MotorSincronizacao>();
        services.AddSingleton<PareamentoApp>();
        services.AddSingleton(p => new GatilhosSincronizacao(p.GetRequiredService<MotorSincronizacao>(), Application.Current!.Dispatcher));
    }

    static void RegistrarTelas(IServiceCollection services)
    {
        services.AddTransient<SincronizacaoViewModel>().AddTransient<SincronizacaoPage>().AddTransient<LeitorQrPage>();
        services.AddTransient<AgendaViewModel>().AddTransient<AgendaPage>();
        services.AddTransient<NovoAgendamentoViewModel>().AddTransient<NovoAgendamentoPage>();
        services.AddTransient<DetalhesAgendamentoViewModel>().AddTransient<DetalhesAgendamentoPage>();
        services.AddTransient<ClientesViewModel>().AddTransient<ClientesPage>();
        services.AddTransient<ClienteFormularioViewModel>().AddTransient<ClienteFormularioPage>();
        services.AddTransient<HistoricoClienteViewModel>().AddTransient<HistoricoClientePage>();
        services.AddTransient<ComandaViewModel>().AddTransient<ComandaPage>();
        services.AddTransient<ListaEsperaViewModel>().AddTransient<ListaEsperaPage>();
    }
}
