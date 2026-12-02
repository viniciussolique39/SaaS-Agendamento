using System.Diagnostics.CodeAnalysis;

namespace AgendamentoLocal.Shared.Comum;

/// <summary>Valor ou erro de negócio. As conversões implícitas permitem "return dto;" e "return Erro.X(...);".</summary>
public sealed class Resultado<T>
{
    Resultado(T? valor, Erro? erro)
    {
        Valor = valor;
        Erro = erro;
    }

    public T? Valor { get; }
    public Erro? Erro { get; }

    [MemberNotNullWhen(true, nameof(Valor))]
    [MemberNotNullWhen(false, nameof(Erro))]
    public bool Sucesso => Erro is null;

    public static implicit operator Resultado<T>(T valor) => new(valor, null);

    public static implicit operator Resultado<T>(Erro erro) => new(default, erro);
}
