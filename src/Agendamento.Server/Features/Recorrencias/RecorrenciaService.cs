using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Agendamentos;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Contratos.Recorrencias;
using AgendamentoLocal.Shared.Disponibilidade;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Server.Features.Recorrencias;

/// <summary>Cliente fixo: gera a série de agendamentos, avisa quais datas estão ocupadas e permite mudar ou encerrar dali em diante.</summary>
public sealed class RecorrenciaService(AgendamentoDbContext db, AgendamentoService agendamentos, AgendaProfissional agenda, FusoHorarioNegocio fusoNegocio)
{
    const string MotivoEncerramento = "Recorrência encerrada";

    public async Task<Resultado<ResultadoRecorrencia>> VerificarAsync(NovaRecorrencia dados)
    {
        if (GeradorRecorrencia.Validar(dados.DataInicio, dados.DataFim, dados.Ocorrencias) is { } mensagem)
            return Erro.Validacao(mensagem);

        if (await db.Servicos.FindAsync(dados.ServicoId) is not { } servico)
            return Erro.Validacao("Serviço não encontrado.");

        var fuso = await fusoNegocio.ObterAsync();
        var ocorrencias = new List<OcorrenciaVerificada>();

        foreach (var data in GeradorRecorrencia.Datas(dados.DataInicio, dados.Frequencia, dados.DataFim, dados.Ocorrencias))
        {
            var inicio = TimeZoneInfo.ConvertTimeToUtc(data.ToDateTime(dados.Hora), fuso);
            var erro = await agenda.ValidarHorarioAsync(dados.ProfissionalId, new Intervalo(inicio, inicio.AddMinutes(servico.DuracaoMinutos)), encaixe: false);
            ocorrencias.Add(new OcorrenciaVerificada(data, inicio, erro is null, erro?.Mensagem));
        }

        return new ResultadoRecorrencia(null, ocorrencias);
    }

    public async Task<Resultado<ResultadoRecorrencia>> CriarAsync(NovaRecorrencia dados)
    {
        var verificacao = await VerificarAsync(dados);

        if (!verificacao.Sucesso)
            return verificacao;

        var recorrencia = db.Recorrencias.Add(new Recorrencia
        {
            Id = dados.Id ?? Guid.CreateVersion7(),
            ClienteId = dados.ClienteId,
            ServicoId = dados.ServicoId,
            ProfissionalId = dados.ProfissionalId,
            Frequencia = dados.Frequencia,
            Hora = dados.Hora,
            DataInicio = dados.DataInicio,
            DataFim = dados.DataFim,
            Ocorrencias = dados.Ocorrencias
        }).Entity;
        await db.SaveChangesAsync();

        var ocorrencias = new List<OcorrenciaVerificada>();
        foreach (var ocorrencia in verificacao.Valor.Ocorrencias)
            ocorrencias.Add(ocorrencia.Livre ? await AgendarAsync(recorrencia, ocorrencia) : ocorrencia);

        return new ResultadoRecorrencia(recorrencia.Id, ocorrencias);
    }

    /// <summary>Situação das próximas ocorrências da série: canceladas, com falta ou em conflito de horário aparecem como não livres.</summary>
    public async Task<Resultado<ResultadoRecorrencia>> SituacaoAsync(Guid id)
    {
        if (!await db.Recorrencias.AnyAsync(r => r.Id == id))
            return Erro.NaoEncontrado("Recorrência não encontrada.");

        var fuso = await fusoNegocio.ObterAsync();
        var agora = DateTime.UtcNow.AddHours(-12);
        var proximas = await db.Agendamentos.AsNoTracking().Where(a => a.RecorrenciaId == id && a.Inicio >= agora).OrderBy(a => a.Inicio).ToListAsync();

        return new ResultadoRecorrencia(id, [.. proximas.Select(a => new OcorrenciaVerificada(
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(a.Inicio, fuso)), a.Inicio,
            RegrasAgendamento.Ativo(a.Status) && !a.EmConflito,
            a.EmConflito ? "Conflito de horário" : RegrasAgendamento.Ativo(a.Status) ? null : RegrasAgendamento.Descrever(a.Status),
            a.Id))]);
    }

    /// <summary>Encerra a série a partir de uma data: cancela as ocorrências seguintes ainda não atendidas.</summary>
    public async Task<Resultado<int>> EncerrarAsync(Guid id, DateOnly aPartirDe)
    {
        if (await db.Recorrencias.FindAsync(id) is not { } recorrencia)
            return Erro.NaoEncontrado("Recorrência não encontrada.");

        var seguintes = await SeguintesAsync(id, aPartirDe);
        foreach (var agendamento in seguintes)
            await agendamentos.AlterarStatusAsync(agendamento.Id, new AlterarStatus(StatusAgendamento.Cancelado, MotivoEncerramento));

        recorrencia.DataFim = aPartirDe.AddDays(-1);
        await db.SaveChangesAsync();

        return seguintes.Count;
    }

    /// <summary>Muda hora e/ou profissional de todas as ocorrências a partir de uma data; as que não couberem voltam como ocupadas.</summary>
    public async Task<Resultado<ResultadoRecorrencia>> AlterarAsync(Guid id, AlterarRecorrencia dados)
    {
        if (await db.Recorrencias.FindAsync(id) is not { } recorrencia)
            return Erro.NaoEncontrado("Recorrência não encontrada.");

        var fuso = await fusoNegocio.ObterAsync();
        var ocorrencias = new List<OcorrenciaVerificada>();

        foreach (var agendamento in await SeguintesAsync(id, dados.APartirDe))
        {
            var data = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(agendamento.Inicio, fuso));
            var inicio = TimeZoneInfo.ConvertTimeToUtc(data.ToDateTime(dados.Hora), fuso);
            var resultado = await agendamentos.RemarcarAsync(agendamento.Id, new Remarcar(inicio, dados.ProfissionalId));
            ocorrencias.Add(new OcorrenciaVerificada(data, inicio, resultado.Sucesso, resultado.Erro?.Mensagem, resultado.Sucesso ? agendamento.Id : null));
        }

        (recorrencia.Hora, recorrencia.ProfissionalId) = (dados.Hora, dados.ProfissionalId ?? recorrencia.ProfissionalId);
        await db.SaveChangesAsync();

        return new ResultadoRecorrencia(id, ocorrencias);
    }

    async Task<OcorrenciaVerificada> AgendarAsync(Recorrencia recorrencia, OcorrenciaVerificada ocorrencia)
    {
        var criado = await agendamentos.CriarAsync(new NovoAgendamento(recorrencia.ClienteId, recorrencia.ProfissionalId, ocorrencia.Inicio, [recorrencia.ServicoId]));

        if (!criado.Sucesso)
            return ocorrencia with { Livre = false, Motivo = criado.Erro.Mensagem };

        (await db.Agendamentos.FindAsync(criado.Valor.Id))!.RecorrenciaId = recorrencia.Id;
        await db.SaveChangesAsync();

        return ocorrencia with { AgendamentoId = criado.Valor.Id };
    }

    async Task<List<Agendamento>> SeguintesAsync(Guid recorrenciaId, DateOnly aPartirDe)
    {
        var inicio = TimeZoneInfo.ConvertTimeToUtc(aPartirDe.ToDateTime(TimeOnly.MinValue), await fusoNegocio.ObterAsync());

        return [.. (await db.Agendamentos.Where(a => a.RecorrenciaId == recorrenciaId && a.Inicio >= inicio).OrderBy(a => a.Inicio).ToListAsync())
            .Where(a => RegrasAgendamento.PodeRemarcar(a.Status))];
    }
}
