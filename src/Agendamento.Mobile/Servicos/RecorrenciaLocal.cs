using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Contratos.Recorrencias;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Mobile.Servicos;

/// <summary>Cria a série offline com o mesmo GeradorRecorrencia do servidor; datas ocupadas ficam de fora e são informadas.</summary>
public sealed class RecorrenciaLocal(FabricaBanco fabrica, CatalogoLocal catalogo, AgendamentosLocais agendamentos)
{
    public async Task<Resultado<ResultadoRecorrencia>> CriarAsync(NovaRecorrencia dados)
    {
        if (GeradorRecorrencia.Validar(dados.DataInicio, dados.DataFim, dados.Ocorrencias) is { } mensagem)
            return Erro.Validacao(mensagem);

        var fuso = await catalogo.FusoAsync();
        var recorrenciaId = await SalvarAsync(dados);
        var ocorrencias = new List<OcorrenciaVerificada>();

        foreach (var data in GeradorRecorrencia.Datas(dados.DataInicio, dados.Frequencia, dados.DataFim, dados.Ocorrencias))
        {
            var inicio = TimeZoneInfo.ConvertTimeToUtc(data.ToDateTime(dados.Hora), fuso);
            var criado = await agendamentos.CriarAsync(new NovoAgendamento(dados.ClienteId, dados.ProfissionalId, inicio, [dados.ServicoId]));

            if (criado.Sucesso)
                await VincularAsync(criado.Valor, recorrenciaId);

            ocorrencias.Add(new OcorrenciaVerificada(data, inicio, criado.Sucesso, criado.Erro?.Mensagem, criado.Sucesso ? criado.Valor : null));
        }

        return new ResultadoRecorrencia(recorrenciaId, ocorrencias);
    }

    async Task<Guid> SalvarAsync(NovaRecorrencia d)
    {
        await using var banco = fabrica.Criar();
        var recorrencia = banco.Recorrencias.Add(new Recorrencia
        {
            ClienteId = d.ClienteId,
            ServicoId = d.ServicoId,
            ProfissionalId = d.ProfissionalId,
            Frequencia = d.Frequencia,
            Hora = d.Hora,
            DataInicio = d.DataInicio,
            DataFim = d.DataFim,
            Ocorrencias = d.Ocorrencias
        }).Entity;
        await banco.SaveChangesAsync();

        return recorrencia.Id;
    }

    async Task VincularAsync(Guid agendamentoId, Guid recorrenciaId)
    {
        await using var banco = fabrica.Criar();
        (await banco.Agendamentos.FindAsync(agendamentoId))!.RecorrenciaId = recorrenciaId;
        await banco.SaveChangesAsync();
    }
}
