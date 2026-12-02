using AgendamentoLocal.Mobile.Dados;

namespace AgendamentoLocal.Mobile.Servicos;

/// <summary>Igual ao servidor: o pagamento entra numa comanda; quitada, ela fecha e o atendimento é concluído.</summary>
public sealed class PagamentosLocais(FabricaBanco fabrica, TimeProvider relogio)
{
    public async Task<Resultado<Guid>> RegistrarAsync(Guid agendamentoId, decimal valor, FormaPagamento forma)
    {
        if (valor <= 0)
            return Erro.Validacao("O valor do pagamento deve ser maior que zero.");

        await using var banco = fabrica.Criar();
        var agendamento = await banco.Agendamentos.FindAsync(agendamentoId);

        if (agendamento is null or { Status: StatusAgendamento.Cancelado or StatusAgendamento.Faltou })
            return Erro.Validacao("Não é possível registrar pagamento deste agendamento.");

        var comanda = await banco.Comandas.FirstOrDefaultAsync(c => c.AgendamentoId == agendamentoId && c.Status != StatusComanda.Cancelada)
            ?? await AbrirAsync(banco, agendamento);

        if (comanda.Status != StatusComanda.Aberta)
            return Erro.Validacao("A comanda deste agendamento já está fechada.");

        banco.Pagamentos.Add(new Pagamento { ComandaId = comanda.Id, Valor = valor, Forma = forma, Data = relogio.GetUtcNow().UtcDateTime });

        var pago = await banco.Pagamentos.Where(p => p.ComandaId == comanda.Id).Select(p => p.Valor).ToListAsync();

        if (pago.Sum() + valor >= comanda.Total)
        {
            comanda.Status = StatusComanda.Fechada;
            agendamento.Status = StatusAgendamento.Concluido;
        }

        await banco.SaveChangesAsync();
        return comanda.Id;
    }

    static async Task<Comanda> AbrirAsync(BancoLocal banco, Agendamento agendamento)
    {
        var itens = await banco.AgendamentosServicos.Where(i => i.AgendamentoId == agendamento.Id).ToListAsync();
        var nomes = await banco.Servicos.IgnoreQueryFilters().ToDictionaryAsync(s => s.Id, s => s.Nome);
        var comanda = new Comanda { AgendamentoId = agendamento.Id, ClienteId = agendamento.ClienteId, ProfissionalId = agendamento.ProfissionalId, Status = StatusComanda.Aberta, Total = itens.Sum(i => i.Preco) };

        banco.Comandas.Add(comanda);
        banco.ComandasItens.AddRange(itens.Select(i => new ComandaItem
        {
            ComandaId = comanda.Id,
            Tipo = TipoItemComanda.Servico,
            ItemId = i.ServicoId,
            Descricao = nomes.GetValueOrDefault(i.ServicoId, "Serviço"),
            PrecoUnitario = i.Preco,
            ProfissionalId = agendamento.ProfissionalId
        }));

        return comanda;
    }
}
