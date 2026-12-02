using AgendamentoLocal.Instalacao;

var argumentos = Argumentos.Ler(args);
using var saida = new Saida(Path.Combine(Locais.Logs, $"instalacao-{DateTime.Now:yyyyMMdd-HHmmss}.log"));

if (!Administrador.EstaComoAdministrador())
{
    saida.Erro("Execute o Instalador.exe como administrador.");
    Pergunta.AguardarEnter(argumentos.Silencioso);
    return CodigoSaida.SemPermissao;
}

try
{
    var codigo = await new Instalacao(argumentos, saida).ExecutarAsync();
    Pergunta.AguardarEnter(argumentos.Silencioso);
    return codigo;
}
catch (Exception erro)
{
    saida.Erro(erro.Message);
    saida.Registrar(erro.ToString());
    Pergunta.AguardarEnter(argumentos.Silencioso);
    return CodigoSaida.Erro;
}
