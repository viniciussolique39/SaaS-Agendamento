using System.Text.Json;
using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Shared.Contratos.Negocio;
using AgendamentoLocal.Shared.Contratos.Sync;
using AgendamentoLocal.Shared.Sincronizacao;

namespace AgendamentoLocal.Mobile.Sincronizacao;

/// <summary>Grava no celular o que veio do servidor, sem atropelar o que ainda está pendente de envio.</summary>
public static class AplicadorLocal
{
    public static async Task<int> AplicarAsync(BancoLocal banco, IEnumerable<RegistroSync> registros)
    {
        banco.AplicandoDoServidor = true;
        var aplicados = 0;

        foreach (var registro in registros)
        {
            if (EntidadesSync.Tipo(registro.Entidade) is { } tipo)
                aplicados += await PorTipo.InvocarAsync<int>(typeof(AplicadorLocal), nameof(AplicarDoTipoAsync), tipo, banco, registro);
        }

        await banco.SaveChangesAsync();
        return aplicados;
    }

    public static async Task AplicarNegocioAsync(BancoLocal banco, NegocioDto negocio)
    {
        banco.AplicandoDoServidor = true;
        var local = await banco.Negocios.FirstOrDefaultAsync() ?? banco.Negocios.Add(new Negocio { Nome = "" }).Entity;

        (local.Nome, local.Telefone, local.Endereco, local.FusoHorario) = (negocio.Nome, negocio.Telefone, negocio.Endereco, negocio.FusoHorario);
        (local.ServerId, local.IntervaloSincronizacaoMinutos) = (negocio.ServerId, negocio.IntervaloSincronizacaoMinutos);
        await banco.SaveChangesAsync();
    }

    static async Task<int> AplicarDoTipoAsync<T>(BancoLocal banco, RegistroSync registro) where T : EntidadeSincronizavel
    {
        var recebido = registro.Dados.Deserialize<T>(JsonSync.Opcoes)!;
        var local = await banco.Set<T>().IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == recebido.Id);

        if (local is null)
        {
            banco.Set<T>().Add(recebido);
            return 1;
        }

        // Alterado no celular depois do último envio: o próximo push manda, e o servidor mescla.
        if (banco.Entry(local).Property<StatusSincronizacao>(BancoLocal.CampoStatus).CurrentValue == StatusSincronizacao.Pendente)
            return 0;

        banco.Entry(local).CurrentValues.SetValues(recebido);
        banco.Entry(local).Property<StatusSincronizacao>(BancoLocal.CampoStatus).CurrentValue = StatusSincronizacao.Sincronizado;
        return 1;
    }
}
