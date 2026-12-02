using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Recibos;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Server.Features.Comandas;

public sealed class ReciboService(AgendamentoDbContext db, FusoHorarioNegocio fusoNegocio, TimeProvider relogio)
{
    /// <summary>Número sequencial dado só pelo servidor: comandas fechadas offline recebem o número quando sincronizam.</summary>
    public async Task EmitirSeFaltarAsync(Guid comandaId)
    {
        if (await db.Recibos.IgnoreQueryFilters().AnyAsync(r => r.ComandaId == comandaId))
            return;

        var proximo = (await db.Recibos.IgnoreQueryFilters().MaxAsync(r => (long?)r.Numero) ?? 0) + 1;
        db.Recibos.Add(new Recibo { ComandaId = comandaId, Numero = proximo, EmitidoEm = relogio.GetUtcNow().UtcDateTime });
        await db.SaveChangesAsync();
    }

    public async Task<Resultado<byte[]>> GerarPdfAsync(Guid comandaId, FormatoRecibo formato) =>
        await MontarAsync(comandaId) is { } dados ? GeradorRecibo.Gerar(dados, formato) : Erro.NaoEncontrado("Comanda não encontrada.");

    async Task<DadosRecibo?> MontarAsync(Guid comandaId)
    {
        if (await db.Comandas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == comandaId) is not { } comanda)
            return null;

        var negocio = await db.Negocios.AsNoTracking().FirstAsync();
        var recibo = await db.Recibos.AsNoTracking().FirstOrDefaultAsync(r => r.ComandaId == comandaId);
        var itens = await db.ComandasItens.AsNoTracking().Where(i => i.ComandaId == comandaId).ToListAsync();
        var pagamentos = await db.Pagamentos.AsNoTracking().Where(p => p.ComandaId == comandaId).OrderBy(p => p.Data).ToListAsync();
        var cliente = await db.Clientes.IgnoreQueryFilters().Where(c => c.Id == comanda.ClienteId).Select(c => c.Nome).FirstAsync();
        var profissional = await db.Profissionais.IgnoreQueryFilters().Where(p => p.Id == comanda.ProfissionalId).Select(p => p.Nome).FirstAsync();
        var emitido = TimeZoneInfo.ConvertTimeFromUtc(recibo?.EmitidoEm ?? relogio.GetUtcNow().UtcDateTime, await fusoNegocio.ObterAsync());

        return new DadosRecibo(negocio.Nome, negocio.Telefone, negocio.Endereco, recibo?.Numero, emitido, cliente, profissional,
            [.. itens.Select(i => new LinhaRecibo(i.Descricao, i.Quantidade, i.PrecoUnitario, CalculoComanda.TotalItem(i)))],
            CalculoComanda.Subtotal(itens), comanda.Desconto, comanda.Total, [.. pagamentos.Select(p => (p.Forma, p.Valor))]);
    }
}
