using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Shared.Contratos.Clientes;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Mobile.Servicos;

/// <summary>Histórico e indicadores do cliente calculados offline com o mesmo CalculoIndicadores do servidor.</summary>
public sealed class HistoricoClienteLocal(FabricaBanco fabrica, SessaoLocal sessao)
{
    public async Task<HistoricoCliente?> ObterAsync(Guid clienteId)
    {
        await using var banco = fabrica.Criar();
        var cliente = await banco.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == clienteId);

        if (cliente is null)
            return null;

        var visitas = await VisitasAsync(banco, clienteId);
        var observacoes = await banco.ClientesObservacoes.AsNoTracking().Where(o => o.ClienteId == clienteId).OrderByDescending(o => o.Data)
            .Select(o => new ClienteObservacaoDto(o.Id, o.Texto, o.AutorId == sessao.UsuarioId ? sessao.UsuarioNome : null, o.Data)).ToListAsync();

        return new HistoricoCliente(
            new ClienteDto(cliente.Id, cliente.Nome, cliente.Telefone, cliente.Email, cliente.Nascimento, cliente.Observacoes),
            CalculoIndicadores.Calcular(visitas),
            [.. visitas.Select(v => v.Visita)],
            observacoes,
            []);
    }

    static async Task<List<VisitaDetalhada>> VisitasAsync(BancoLocal banco, Guid clienteId)
    {
        var agendamentos = await banco.Agendamentos.AsNoTracking().Where(a => a.ClienteId == clienteId).OrderByDescending(a => a.Inicio).ToListAsync();
        var dtos = await AgendaLocal.MontarAsync(banco, agendamentos);
        var ids = agendamentos.Select(a => a.Id).ToList();
        var comandas = await banco.Comandas.AsNoTracking().Where(c => c.AgendamentoId != null && ids.Contains(c.AgendamentoId.Value)).ToListAsync();
        var comandaIds = comandas.Select(c => c.Id).ToList();
        var pagamentos = (await banco.Pagamentos.AsNoTracking().Where(p => comandaIds.Contains(p.ComandaId)).ToListAsync())
            .ToLookup(p => comandas.First(c => c.Id == p.ComandaId).AgendamentoId!.Value);

        return [.. dtos.Select(a => new VisitaDetalhada(
            new VisitaCliente(a.Id, a.Inicio, string.Join(", ", a.Servicos.Select(s => s.Nome)), a.ProfissionalNome, a.ValorTotal,
                pagamentos[a.Id].Any() ? string.Join(", ", pagamentos[a.Id].Select(p => FormatoBrasil.Forma(p.Forma)).Distinct()) : null, a.Status),
            [.. a.Servicos.Select(s => s.Nome)],
            pagamentos[a.Id].Sum(p => p.Valor)))];
    }
}
