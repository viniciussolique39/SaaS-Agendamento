using Serilog;
using Serilog.Events;

namespace AgendamentoLocal.Server.Configuracao;

public static class HospedagemExtensions
{
    /// <summary>Configuração, Serviço do Windows, porta e logs. Devolve as opções e os caminhos já resolvidos.</summary>
    public static (OpcoesAgendamento Opcoes, Caminhos Caminhos) ConfigurarHospedagem(this WebApplicationBuilder builder)
    {
        // Instalado: C:\Program Files\Agendamento\servidor\Agendamento.Server.exe lê ..\config\appsettings.json.
        builder.Configuration.AddJsonFile(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "config", "appsettings.json")), optional: true, reloadOnChange: false);

        var opcoes = builder.Configuration.GetSection(OpcoesAgendamento.Secao).Get<OpcoesAgendamento>() ?? new();
        var caminhos = opcoes.ResolverCaminhos(builder.Environment.ContentRootPath);
        caminhos.CriarPastas();

        builder.Host.UseWindowsService(o => o.ServiceName = OpcoesAgendamento.NomeServico);
        builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(30));
        builder.Services.AddSingleton(opcoes);
        builder.Services.AddSingleton(caminhos);
        builder.WebHost.UseUrls($"http://0.0.0.0:{opcoes.Porta}");
        builder.Host.UseSerilog((contexto, log) => ConfigurarLog(log, contexto.Configuration, caminhos));

        return (opcoes, caminhos);
    }

    static void ConfigurarLog(LoggerConfiguration log, IConfiguration configuracao, Caminhos caminhos) => log
        .ReadFrom.Configuration(configuracao)
        .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File(
            Path.Combine(caminhos.Logs, "agendamento-.log"),
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 60,
            outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}");
}
