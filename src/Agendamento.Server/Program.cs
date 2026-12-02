using AgendamentoLocal.Server.Configuracao;
using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Demonstracao;
using AgendamentoLocal.Server.Features;
using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Server.Portal;

var builder = WebApplication.CreateBuilder(args);
var (_, caminhos) = builder.ConfigurarHospedagem();

builder.Services.AddHttpContextAccessor();
builder.Services.AddDados(caminhos.ConexaoBanco);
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

app.UsarEncerramentoLimpo();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAutenticacao();
app.UseAntiforgery();
app.MapDocumentacaoApi();
app.MapFuncionalidades();
app.MapPortal();

app.Run();

public partial class Program;
