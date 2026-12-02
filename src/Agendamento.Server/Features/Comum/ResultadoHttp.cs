namespace AgendamentoLocal.Server.Features.Comum;

public static class ResultadoHttp
{
    public static IResult ParaHttp<T>(this Resultado<T> resultado, Func<T, IResult>? sucesso = null) =>
        resultado.Sucesso
            ? sucesso?.Invoke(resultado.Valor) ?? Results.Ok(resultado.Valor)
            : Problema(resultado.Erro);

    public static IResult Criado<T>(this Resultado<T> resultado, Func<T, string> local) =>
        resultado.ParaHttp(valor => Results.Created(local(valor), valor));

    public static IResult Problema(Erro erro) => erro.Tipo switch
    {
        TipoErro.NaoEncontrado => Results.Problem(erro.Mensagem, statusCode: StatusCodes.Status404NotFound, title: "Não encontrado"),
        TipoErro.Conflito => Results.Problem(erro.Mensagem, statusCode: StatusCodes.Status409Conflict, title: "Conflito"),
        TipoErro.Proibido => Results.Problem(erro.Mensagem, statusCode: StatusCodes.Status403Forbidden, title: "Acesso negado"),
        _ => Results.Problem(erro.Mensagem, statusCode: StatusCodes.Status400BadRequest, title: "Dados inválidos")
    };
}
