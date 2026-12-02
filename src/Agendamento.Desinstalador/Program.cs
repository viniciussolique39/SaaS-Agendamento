using AgendamentoLocal.Instalacao;

var argumentos = Argumentos.Ler(args);

// O log vai para a pasta temporária: a pasta de dados pode ser apagada durante a desinstalação.
using var saida = new Saida(Path.Combine(Path.GetTempPath(), $"agendamento-desinstalacao-{DateTime.Now:yyyyMMdd-HHmmss}.log"));

if (!Administrador.EstaComoAdministrador())
{
    saida.Erro("Execute o Desinstalador.exe como administrador.");
    Pergunta.AguardarEnter(argumentos.Silencioso);
    return CodigoSaida.SemPermissao;
}

try
{
    var codigo = new Desinstalacao(argumentos, saida).Executar();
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
