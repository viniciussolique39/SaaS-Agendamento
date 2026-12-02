using System.Collections.Concurrent;
using System.Reflection;

namespace AgendamentoLocal.Mobile.Sincronizacao;

/// <summary>Chama um método genérico &lt;T&gt; para um Type conhecido só em tempo de execução (uma entidade da lista de sincronização).</summary>
public static class PorTipo
{
    static readonly ConcurrentDictionary<(Type, string, Type), MethodInfo> _cache = new();

    public static Task<T> InvocarAsync<T>(Type dono, string metodo, Type tipo, params object?[] argumentos) =>
        (Task<T>)_cache.GetOrAdd((dono, metodo, tipo), chave =>
                chave.Item1.GetMethod(chave.Item2, BindingFlags.NonPublic | BindingFlags.Static)!.MakeGenericMethod(chave.Item3))
            .Invoke(null, argumentos)!;
}
