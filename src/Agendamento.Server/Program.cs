using AgendamentoLocal.Server.Configuracao;
using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Demonstracao;
using AgendamentoLocal.Server.Features;
using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Server.Portal;

var builder = WebApplication.CreateBuilder(args);

var opcoes = builder.Configuration.GetSection(OpcoesAgendamento.Secao).Get<OpcoesAgendamento>() ?? new();
var caminhoBanco = opcoes.CaminhoBanco(builder.Environment.ContentRootPath);

builder.WebHost.UseUrls($"http://0.0.0.0:{opcoes.Porta}");
builder.Services.AddHttpContextAccessor();
builder.Services.AddDados(caminhoBanco);
builder.Services.AddAutenticacao();
builder.Services.AddApi();
builder.Services.AddFuncionalidades();
builder.Services.AddPortal();

var app = builder.Build();

await app.InicializarBancoAsync();

if (args.Contains(DemonstracaoExtensions.Argumento))
{
    await app.PopularDemonstracaoAsync();
    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAutenticacao();
app.UseAntiforgery();
app.MapDocumentacaoApi();
app.MapFuncionalidades();
app.MapPortal();

app.Run();

public partial class Program;
