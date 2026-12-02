using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Shared.Contratos.Profissionais;
using AgendamentoLocal.Shared.Contratos.Servicos;

namespace AgendamentoLocal.Mobile.Servicos;

/// <summary>Cadastros de apoio (serviços, profissionais, fuso) lidos da cópia local.</summary>
public sealed class CatalogoLocal(FabricaBanco fabrica, SessaoLocal sessao)
{
    public const string FusoPadrao = "America/Campo_Grande";

    public async Task<List<ServicoDto>> ServicosAsync()
    {
        await using var banco = fabrica.Criar();

        return await banco.Servicos.AsNoTracking().Where(s => s.Ativo).OrderBy(s => s.Nome)
            .Select(s => new ServicoDto(s.Id, s.Nome, s.Descricao, s.Preco, s.DuracaoMinutos, s.Ativo))
            .ToListAsync();
    }

    public async Task<List<ProfissionalDto>> ProfissionaisAsync()
    {
        await using var banco = fabrica.Criar();
        var vinculos = (await banco.ProfissionaisServicos.AsNoTracking().ToListAsync()).ToLookup(v => v.ProfissionalId, v => v.ServicoId);

        return [.. (await banco.Profissionais.AsNoTracking().Where(p => p.Ativo).OrderBy(p => p.Nome).ToListAsync())
            .Where(p => !sessao.VeSomenteAPropriaAgenda || p.Id == sessao.ProfissionalId)
            .Select(p => new ProfissionalDto(p.Id, p.Nome, p.Telefone, p.Cor, p.ComissaoPercentual, p.Ativo, [.. vinculos[p.Id]]))];
    }

    public async Task<TimeZoneInfo> FusoAsync()
    {
        await using var banco = fabrica.Criar();
        var id = await banco.Negocios.Select(n => n.FusoHorario).FirstOrDefaultAsync();

        return TimeZoneInfo.TryFindSystemTimeZoneById(id ?? FusoPadrao, out var fuso) ? fuso : TimeZoneInfo.FindSystemTimeZoneById(FusoPadrao);
    }
}
