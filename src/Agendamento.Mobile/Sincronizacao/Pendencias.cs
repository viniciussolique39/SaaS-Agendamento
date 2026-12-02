using System.Text.Json;
using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Shared.Contratos.Sync;
using AgendamentoLocal.Shared.Sincronizacao;

namespace AgendamentoLocal.Mobile.Sincronizacao;

/// <summary>Registros alterados no celular que ainda não foram para o servidor, na ordem de dependência.</summary>
public static class Pendencias
{
    public sealed record Pendente(AlteracaoSync Alteracao, DateTime UpdatedAt);

    public static async Task<List<Pendente>> ListarAsync(BancoLocal banco)
    {
        var pendentes = new List<Pendente>();

        foreach (var tipo in EntidadesSync.EmOrdem)
            pendentes.AddRange(await PorTipo.InvocarAsync<List<Pendente>>(typeof(Pendencias), nameof(ListarDoTipoAsync), tipo, banco));

        return pendentes;
    }

    public static async Task<int> ContarAsync(BancoLocal banco, StatusSincronizacao status)
    {
        var total = 0;

        foreach (var tipo in EntidadesSync.EmOrdem)
            total += await PorTipo.InvocarAsync<int>(typeof(Pendencias), nameof(ContarDoTipoAsync), tipo, banco, status);

        return total;
    }

    static async Task<List<Pendente>> ListarDoTipoAsync<T>(BancoLocal banco) where T : EntidadeSincronizavel =>
        [.. (await banco.Set<T>().IgnoreQueryFilters().AsNoTracking()
                .Where(e => EF.Property<StatusSincronizacao>(e, BancoLocal.CampoStatus) == StatusSincronizacao.Pendente)
                .ToListAsync())
            .Select(e => new Pendente(new AlteracaoSync(typeof(T).Name, e.Id, JsonSerializer.SerializeToElement(e, JsonSync.Opcoes)), e.UpdatedAt))];

    static Task<int> ContarDoTipoAsync<T>(BancoLocal banco, StatusSincronizacao status) where T : EntidadeSincronizavel =>
        banco.Set<T>().IgnoreQueryFilters().CountAsync(e => EF.Property<StatusSincronizacao>(e, BancoLocal.CampoStatus) == status);
}
