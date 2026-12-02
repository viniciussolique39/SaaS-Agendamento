using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace AgendamentoLocal.Server.Features.Sync;

/// <summary>Códigos de pareamento de uso único, válidos por 15 minutos. Ficam só em memória: reiniciar o serviço invalida todos.</summary>
public sealed class CodigosPareamento(TimeProvider relogio)
{
    // Sem 0/O e 1/I/L, que se confundem ao digitar.
    const string Alfabeto = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";
    static readonly TimeSpan _validade = TimeSpan.FromMinutes(15);

    readonly ConcurrentDictionary<string, (Guid UsuarioId, DateTimeOffset Expira)> _codigos = new();

    public (string Codigo, DateTimeOffset Expira) Gerar(Guid usuarioId)
    {
        var codigo = $"{Sortear(4)}-{Sortear(4)}";
        var expira = relogio.GetUtcNow() + _validade;
        _codigos[codigo] = (usuarioId, expira);

        return (codigo, expira);
    }

    /// <summary>Consome o código: um segundo uso, ou depois de expirado, devolve null.</summary>
    public Guid? Consumir(string codigo)
    {
        var chave = codigo.Trim().ToUpperInvariant();

        return _codigos.TryRemove(chave, out var dados) && dados.Expira > relogio.GetUtcNow() ? dados.UsuarioId : null;
    }

    static string Sortear(int tamanho) => new([.. Enumerable.Range(0, tamanho).Select(_ => Alfabeto[RandomNumberGenerator.GetInt32(Alfabeto.Length)])]);
}
