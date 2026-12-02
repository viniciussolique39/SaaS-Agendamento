using AgendamentoLocal.Server.Auditoria;
using AgendamentoLocal.Server.Features.Agendamentos;
using AgendamentoLocal.Server.Features.AuditoriaConsulta;
using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Backups;
using AgendamentoLocal.Server.Features.Bloqueios;
using AgendamentoLocal.Server.Features.Clientes;
using AgendamentoLocal.Server.Features.Comandas;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Server.Features.Disponibilidade;
using AgendamentoLocal.Server.Features.Horarios;
using AgendamentoLocal.Server.Features.Importacao;
using AgendamentoLocal.Server.Features.ListaEspera;
using AgendamentoLocal.Server.Features.Negocios;
using AgendamentoLocal.Server.Features.Produtos;
using AgendamentoLocal.Server.Features.Profissionais;
using AgendamentoLocal.Server.Features.Recorrencias;
using AgendamentoLocal.Server.Features.Relatorios;
using AgendamentoLocal.Server.Features.Servicos;
using AgendamentoLocal.Server.Features.Sync;
using AgendamentoLocal.Server.Features.Usuarios;

namespace AgendamentoLocal.Server.Features;

public static class FuncionalidadesExtensions
{
    public static IServiceCollection AddFuncionalidades(this IServiceCollection services) => services
        .AddScoped<RegistradorAuditoria>()
        .AddScoped<FusoHorarioNegocio>()
        .AddScoped<ExclusaoService>()
        .AddScoped<AuthService>()
        .AddScoped<ServicoService>()
        .AddScoped<ProfissionalService>()
        .AddScoped<HorarioService>()
        .AddScoped<BloqueioService>()
        .AddScoped<ClienteService>()
        .AddScoped<HistoricoClienteService>()
        .AddScoped<AgendaProfissional>()
        .AddScoped<AgendamentoConsulta>()
        .AddScoped<AgendamentoService>()
        .AddScoped<TrilhaAgendamentoService>()
        .AddScoped<ComandaConsulta>()
        .AddScoped<ComandaService>()
        .AddScoped<ReciboService>()
        .AddScoped<ProdutoService>()
        .AddScoped<ListaEsperaService>()
        .AddScoped<RecorrenciaService>()
        .AddMemoryCache()
        .AddScoped<ImportacaoClientesService>()
        .AddScoped<RelatorioService>()
        .AddScoped<AuditoriaService>()
        .AddScoped<LixeiraService>()
        .AddScoped<DisponibilidadeService>()
        .AddScoped<UsuarioService>()
        .AddScoped<NegocioService>()
        .AddScoped<BackupService>()
        .AddSingleton<CodigosPareamento>()
        .AddSingleton<EnderecosServidor>()
        .AddScoped<PareamentoService>()
        .AddScoped<DispositivoService>()
        .AddScoped<AplicadorSync>()
        .AddScoped<SincronizacaoService>()
        .AddHostedService<DescobertaUdpWorker>()
        .AddHostedService<BackupDiarioWorker>();

    public static void MapFuncionalidades(this IEndpointRouteBuilder app)
    {
        app.MapAuth();
        app.MapServicos();
        app.MapProfissionais();
        app.MapHorarios();
        app.MapBloqueios();
        app.MapClientes();
        app.MapAgendamentos();
        app.MapDisponibilidade();
        app.MapUsuarios();
        app.MapNegocio();
        app.MapBackups();
        app.MapPing();
        app.MapSincronizacao();
        app.MapProdutos();
        app.MapComandas();
        app.MapListaEspera();
        app.MapRecorrencias();
        app.MapImportacao();
        app.MapRelatorios();
        app.MapAuditoria();
    }
}
