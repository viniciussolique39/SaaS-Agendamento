using AgendamentoLocal.Server.Configuracao;
using AgendamentoLocal.Server.Dados;

var builder = WebApplication.CreateBuilder(args);

var opcoes = builder.Configuration.GetSection(OpcoesAgendamento.Secao).Get<OpcoesAgendamento>() ?? new();
var caminhoBanco = opcoes.CaminhoBanco(builder.Environment.ContentRootPath);

builder.WebHost.UseUrls($"http://0.0.0.0:{opcoes.Porta}");
builder.Services.AddDados(caminhoBanco);

var app = builder.Build();

await app.InicializarBancoAsync();

app.Run();
