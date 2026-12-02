using System.Security.Cryptography;
using System.Text;

namespace AgendamentoLocal.Server.Features.Auth;

/// <summary>Tokens são aleatórios e longos; SHA-256 basta para não guardá-los em texto puro.</summary>
public static class HashToken
{
    public static string Gerar() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string Calcular(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
