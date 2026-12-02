using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Shared.Contratos.Agendamentos;

namespace AgendamentoLocal.Mobile.Servicos;

/// <summary>Consulta da agenda montando os mesmos DTOs da API, para as telas não dependerem de onde o dado veio.</summary>
public sealed class AgendaLocal(FabricaBanco fabrica, SessaoLocal sessao)
{
    public async Task<List<AgendamentoDto>> ListarAsync(DateTime deUtc, DateTime ateUtc, Guid? profissionalId)
    {
        var filtro = sessao.VeSomenteAPropriaAgenda ? sessao.ProfissionalId : profissionalId;
        await using var banco = fabrica.Criar();

        var agendamentos = await banco.Agendamentos.AsNoTracking()
            .Where(a => a.Inicio < ateUtc && deUtc < a.Fim && (filtro == null || a.ProfissionalId == filtro))
            .OrderBy(a => a.Inicio)
            .ToListAsync();

        return await MontarAsync(banco, agendamentos);
    }

    public async Task<AgendamentoDto?> ObterAsync(Guid id)
    {
        await using var banco = fabrica.Criar();
        var agendamento = await banco.Agendamentos.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);

        return agendamento is null ? null : (await MontarAsync(banco, [agendamento]))[0];
    }

    public static async Task<List<AgendamentoDto>> MontarAsync(BancoLocal banco, List<Agendamento> agendamentos)
    {
        var ids = agendamentos.Select(a => a.Id).ToList();
        var clientes = await banco.Clientes.IgnoreQueryFilters().AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Nome);
        var profissionais = await banco.Profissionais.IgnoreQueryFilters().AsNoTracking().ToDictionaryAsync(p => p.Id);
        var servicos = await banco.Servicos.IgnoreQueryFilters().AsNoTracking().ToDictionaryAsync(s => s.Id, s => s.Nome);
        var itens = (await banco.AgendamentosServicos.AsNoTracking().Where(i => ids.Contains(i.AgendamentoId)).ToListAsync())
            .ToLookup(i => i.AgendamentoId, i => new AgendamentoServicoDto(i.ServicoId, servicos.GetValueOrDefault(i.ServicoId, "?"), i.Preco, i.DuracaoMinutos));

        return [.. agendamentos.Select(a => new AgendamentoDto(
            a.Id, a.ClienteId, clientes.GetValueOrDefault(a.ClienteId, "Cliente"),
            a.ProfissionalId, profissionais.GetValueOrDefault(a.ProfissionalId)?.Nome ?? "?", profissionais.GetValueOrDefault(a.ProfissionalId)?.Cor ?? "#2563EB",
            a.Inicio, a.Fim, a.Status, a.ValorTotal, a.MotivoCancelamento, a.EmConflito, a.Encaixe, [.. itens[a.Id]], a.RecorrenciaId))];
    }
}
