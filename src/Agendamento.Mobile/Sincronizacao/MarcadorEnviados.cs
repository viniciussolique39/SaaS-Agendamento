using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Shared.Contratos.Sync;
using AgendamentoLocal.Shared.Sincronizacao;

namespace AgendamentoLocal.Mobile.Sincronizacao;

/// <summary>Depois do push, marca cada registro conforme a resposta do servidor.</summary>
public static class MarcadorEnviados
{
    public static async Task MarcarAsync(BancoLocal banco, IEnumerable<ResultadoItemSync> resultados, IReadOnlyDictionary<Guid, DateTime> enviadosEm)
    {
        banco.AplicandoDoServidor = true;

        foreach (var resultado in resultados)
        {
            if (EntidadesSync.Tipo(resultado.Entidade) is { } tipo && enviadosEm.TryGetValue(resultado.Id, out var updatedAt))
                await PorTipo.InvocarAsync<bool>(typeof(MarcadorEnviados), nameof(MarcarDoTipoAsync), tipo, banco, resultado, updatedAt);
        }

        await banco.SaveChangesAsync();
    }

    // Rejeitado fica como Conflito para aparecer na tela; o resto já está no servidor.
    // Se o registro mudou de novo durante o envio, continua Pendente.
    static async Task<bool> MarcarDoTipoAsync<T>(BancoLocal banco, ResultadoItemSync resultado, DateTime updatedAt) where T : EntidadeSincronizavel
    {
        var local = await banco.Set<T>().IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == resultado.Id);

        if (local is null || local.UpdatedAt != updatedAt)
            return false;

        banco.Entry(local).Property<StatusSincronizacao>(BancoLocal.CampoStatus).CurrentValue =
            resultado.Status == StatusItemSync.Rejeitado ? StatusSincronizacao.Conflito : StatusSincronizacao.Sincronizado;

        return true;
    }
}
