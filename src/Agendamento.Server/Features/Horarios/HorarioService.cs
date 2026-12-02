using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Horarios;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Server.Features.Horarios;

public sealed class HorarioService(AgendamentoDbContext db)
{
    public async Task<List<HorarioTrabalhoDto>> ListarAsync(Guid? profissionalId) =>
        await db.HorariosTrabalho.AsNoTracking()
            .Where(h => profissionalId == null || h.ProfissionalId == profissionalId)
            .OrderBy(h => h.ProfissionalId).ThenBy(h => h.DiaSemana).ThenBy(h => h.Inicio)
            .Select(h => ParaDto(h))
            .ToListAsync();

    public async Task<Resultado<HorarioTrabalhoDto>> CriarAsync(SalvarHorarioTrabalho dados)
    {
        var id = dados.Id ?? Guid.CreateVersion7();

        if (await db.IdEmUsoAsync<HorarioTrabalho>(id))
            return DbContextExtensions.IdRepetido();

        if (await ValidarAsync(dados, id) is { } erro)
            return erro;

        var horario = Aplicar(new HorarioTrabalho { Id = id }, dados);
        db.HorariosTrabalho.Add(horario);
        await db.SaveChangesAsync();

        return ParaDto(horario);
    }

    public async Task<Resultado<HorarioTrabalhoDto>> AtualizarAsync(Guid id, SalvarHorarioTrabalho dados)
    {
        var horario = await db.HorariosTrabalho.FindAsync(id);

        if (horario is null)
            return Erro.NaoEncontrado("Horário não encontrado.");

        if (await ValidarAsync(dados, id) is { } erro)
            return erro;

        Aplicar(horario, dados);
        await db.SaveChangesAsync();

        return ParaDto(horario);
    }

    async Task<Erro?> ValidarAsync(SalvarHorarioTrabalho dados, Guid id)
    {
        if (RegrasHorario.Validar(dados) is { } mensagem)
            return Erro.Validacao(mensagem);

        if (!await db.Profissionais.AnyAsync(p => p.Id == dados.ProfissionalId))
            return Erro.Validacao("Profissional não encontrado.");

        var outros = await db.HorariosTrabalho
            .Where(h => h.ProfissionalId == dados.ProfissionalId && h.DiaSemana == dados.DiaSemana && h.Id != id)
            .ToListAsync();

        return outros.Any(h => RegrasHorario.Sobrepoe(dados, h))
            ? Erro.Conflito("Já existe um expediente nesse dia que se sobrepõe a este horário.")
            : null;
    }

    static HorarioTrabalho Aplicar(HorarioTrabalho h, SalvarHorarioTrabalho dados)
    {
        h.ProfissionalId = dados.ProfissionalId;
        h.DiaSemana = dados.DiaSemana;
        h.Inicio = dados.Inicio;
        h.Fim = dados.Fim;
        h.IntervaloInicio = dados.IntervaloInicio;
        h.IntervaloFim = dados.IntervaloFim;

        return h;
    }

    static HorarioTrabalhoDto ParaDto(HorarioTrabalho h) =>
        new(h.Id, h.ProfissionalId, h.DiaSemana, h.Inicio, h.Fim, h.IntervaloInicio, h.IntervaloFim);
}
