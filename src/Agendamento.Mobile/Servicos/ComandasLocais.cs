using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Shared.Contratos.Comandas;
using AgendamentoLocal.Shared.Recibos;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Mobile.Servicos;

/// <summary>Comanda offline com as mesmas regras do servidor (CalculoComanda). O número do recibo vem na sincronização.</summary>
public sealed class ComandasLocais(FabricaBanco fabrica, CatalogoLocal catalogo, TimeProvider relogio)
{
    public async Task<Guid> AbrirDoAgendamentoAsync(Guid agendamentoId)
    {
        await using var banco = fabrica.Criar();

        if (await banco.Comandas.FirstOrDefaultAsync(c => c.AgendamentoId == agendamentoId && c.Status != StatusComanda.Cancelada) is { } existente)
            return existente.Id;

        var agendamento = await banco.Agendamentos.SingleAsync(a => a.Id == agendamentoId);
        var itens = await banco.AgendamentosServicos.Where(i => i.AgendamentoId == agendamentoId).ToListAsync();
        var nomes = await banco.Servicos.IgnoreQueryFilters().ToDictionaryAsync(s => s.Id, s => s.Nome);
        var comanda = banco.Comandas.Add(new Comanda { AgendamentoId = agendamentoId, ClienteId = agendamento.ClienteId, ProfissionalId = agendamento.ProfissionalId, Status = StatusComanda.Aberta, Total = itens.Sum(i => i.Preco) }).Entity;

        banco.ComandasItens.AddRange(itens.Select(i => new ComandaItem
        {
            ComandaId = comanda.Id,
            Tipo = TipoItemComanda.Servico,
            ItemId = i.ServicoId,
            Descricao = nomes.GetValueOrDefault(i.ServicoId, "Serviço"),
            PrecoUnitario = i.Preco,
            ProfissionalId = agendamento.ProfissionalId
        }));
        await banco.SaveChangesAsync();

        return comanda.Id;
    }

    public async Task<ComandaDto?> ObterAsync(Guid id)
    {
        await using var banco = fabrica.Criar();

        if (await banco.Comandas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id) is not { } c)
            return null;

        var itens = await banco.ComandasItens.AsNoTracking().Where(i => i.ComandaId == id).ToListAsync();
        var pagamentos = await banco.Pagamentos.AsNoTracking().Where(p => p.ComandaId == id).OrderBy(p => p.Data).ToListAsync();
        var cliente = await banco.Clientes.IgnoreQueryFilters().Where(x => x.Id == c.ClienteId).Select(x => x.Nome).FirstOrDefaultAsync();
        var profissional = await banco.Profissionais.IgnoreQueryFilters().Where(x => x.Id == c.ProfissionalId).Select(x => x.Nome).FirstOrDefaultAsync();
        var recibo = await banco.Recibos.AsNoTracking().Where(r => r.ComandaId == id).Select(r => (long?)r.Numero).FirstOrDefaultAsync();

        return new ComandaDto(c.Id, c.AgendamentoId, c.ClienteId, cliente ?? "Cliente", c.ProfissionalId, profissional ?? "", c.Status,
            CalculoComanda.Subtotal(itens), c.Desconto, c.Total, pagamentos.Sum(p => p.Valor), recibo, c.CreatedAt,
            [.. itens.Select(i => new ComandaItemDto(i.Id, i.Tipo, i.ItemId, i.Descricao, i.Quantidade, i.PrecoUnitario, i.Desconto, CalculoComanda.TotalItem(i)))],
            [.. pagamentos.Select(p => new PagamentoDto(p.Id, p.Valor, p.Forma, p.Data))]);
    }

    public async Task<Resultado<Guid>> AdicionarItemAsync(Guid comandaId, TipoItemComanda tipo, Guid itemId, decimal quantidade)
    {
        await using var banco = fabrica.Criar();
        var comanda = await banco.Comandas.FindAsync(comandaId);
        var item = tipo == TipoItemComanda.Servico
            ? await banco.Servicos.Where(s => s.Id == itemId).Select(s => new { s.Nome, s.Preco }).FirstOrDefaultAsync()
            : await banco.Produtos.Where(p => p.Id == itemId).Select(p => new { p.Nome, p.Preco }).FirstOrDefaultAsync();

        if (comanda is not { Status: StatusComanda.Aberta } || item is null || quantidade <= 0)
            return Erro.Validacao("Não foi possível adicionar o item.");

        banco.ComandasItens.Add(new ComandaItem
        {
            ComandaId = comandaId,
            Tipo = tipo,
            ItemId = itemId,
            Descricao = item.Nome,
            Quantidade = quantidade,
            PrecoUnitario = item.Preco,
            ProfissionalId = tipo == TipoItemComanda.Servico ? comanda.ProfissionalId : null
        });
        await banco.SaveChangesAsync();

        comanda.Total = CalculoComanda.Total(await banco.ComandasItens.Where(i => i.ComandaId == comandaId).ToListAsync(), comanda.Desconto);
        await banco.SaveChangesAsync();

        return comandaId;
    }

    public async Task<Resultado<Guid>> FecharAsync(Guid comandaId, decimal desconto, IReadOnlyList<(decimal Valor, FormaPagamento Forma)> pagamentos)
    {
        await using var banco = fabrica.Criar();
        var comanda = await banco.Comandas.FindAsync(comandaId);

        if (comanda is not { Status: StatusComanda.Aberta })
            return Erro.Validacao("A comanda não está aberta.");

        var total = CalculoComanda.Total(await banco.ComandasItens.Where(i => i.ComandaId == comandaId).ToListAsync(), desconto);

        if (CalculoComanda.ValidarFechamento(total, pagamentos) is { } mensagem)
            return Erro.Validacao(mensagem);

        (comanda.Desconto, comanda.Total, comanda.Status) = (desconto, total, StatusComanda.Fechada);
        banco.Pagamentos.AddRange(pagamentos.Select(p => new Pagamento { ComandaId = comandaId, Valor = p.Valor, Forma = p.Forma, Data = relogio.GetUtcNow().UtcDateTime }));

        if (comanda.AgendamentoId is { } agendamentoId && await banco.Agendamentos.FindAsync(agendamentoId) is { } agendamento)
            agendamento.Status = StatusAgendamento.Concluido;

        await banco.SaveChangesAsync();
        return comandaId;
    }

    public async Task<byte[]?> ReciboAsync(Guid comandaId, FormatoRecibo formato)
    {
        if (await ObterAsync(comandaId) is not { } c)
            return null;

        await using var banco = fabrica.Criar();
        var negocio = await banco.Negocios.AsNoTracking().FirstOrDefaultAsync();
        var fuso = await catalogo.FusoAsync();
        var dados = new DadosRecibo(negocio?.Nome ?? "Agendamento", negocio?.Telefone, negocio?.Endereco, c.ReciboNumero,
            TimeZoneInfo.ConvertTimeFromUtc(relogio.GetUtcNow().UtcDateTime, fuso), c.ClienteNome, c.ProfissionalNome,
            [.. c.Itens.Select(i => new LinhaRecibo(i.Descricao, i.Quantidade, i.PrecoUnitario, i.Total))], c.Subtotal, c.Desconto, c.Total,
            [.. c.Pagamentos.Select(p => (p.Forma, p.Valor))]);

        return GeradorRecibo.Gerar(dados, formato);
    }
}
