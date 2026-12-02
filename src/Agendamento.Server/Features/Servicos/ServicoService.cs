using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Servicos;

namespace AgendamentoLocal.Server.Features.Servicos;

public sealed class ServicoService(AgendamentoDbContext db)
{
    public async Task<List<ServicoDto>> ListarAsync(bool incluirInativos = false) =>
        await db.Servicos.AsNoTracking()
            .Where(s => incluirInativos || s.Ativo)
            .OrderBy(s => s.Nome)
            .Select(s => s.ParaDto())
            .ToListAsync();

    public async Task<ServicoDto?> ObterAsync(Guid id) =>
        (await db.Servicos.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id))?.ParaDto();

    public async Task<Resultado<ServicoDto>> CriarAsync(SalvarServico dados)
    {
        var id = dados.Id ?? Guid.CreateVersion7();

        if (await db.IdEmUsoAsync<Servico>(id))
            return DbContextExtensions.IdRepetido();

        var servico = new Servico { Id = id, Nome = "" }.Aplicar(dados);
        db.Servicos.Add(servico);
        await db.SaveChangesAsync();

        return servico.ParaDto();
    }

    public async Task<Resultado<ServicoDto>> AtualizarAsync(Guid id, SalvarServico dados)
    {
        var servico = await db.Servicos.FindAsync(id);

        if (servico is null)
            return Erro.NaoEncontrado("Serviço não encontrado.");

        servico.Aplicar(dados);
        await db.SaveChangesAsync();

        return servico.ParaDto();
    }
}
