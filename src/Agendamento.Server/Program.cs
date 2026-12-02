using AgendamentoLocal.Server.Configuracao;
using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features;
using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;

var builder = WebApplication.CreateBuilder(args);

var opcoes = builder.Configuration.GetSection(OpcoesAgendamento.Secao).Get<OpcoesAgendamento>() ?? new();
var caminhoBanco = opcoes.CaminhoBanco(builder.Environment.ContentRootPath);

builder.WebHost.UseUrls($"http://0.0.0.0:{opcoes.Porta}");
builder.Services.AddHttpContextAccessor();
builder.Services.AddDados(caminhoBanco);
builder.Services.AddAutenticacao();
builder.Services.AddApi();
builder.Services.AddFuncionalidades();

var app = builder.Build();

await app.InicializarBancoAsync();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAutenticacao();
app.MapDocumentacaoApi();
app.MapFuncionalidades();

app.Run();

public partial class Program;
