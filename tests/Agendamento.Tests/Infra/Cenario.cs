using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Contratos.Clientes;
using AgendamentoLocal.Shared.Contratos.Horarios;
using AgendamentoLocal.Shared.Contratos.Profissionais;
using AgendamentoLocal.Shared.Contratos.Servicos;

namespace AgendamentoLocal.Tests.Infra;

/// <summary>Monta um profissional com expediente das 9h às 18h (almoço 12h–13h) todos os dias, um serviço de 30 min e um cliente.</summary>
public sealed record Cenario(HttpClient Api, ProfissionalDto Profissional, ServicoDto Servico, ClienteDto Cliente)
{
    static readonly TimeZoneInfo _fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Campo_Grande");

    // Daqui a uma semana, para nunca cair em horário que já passou.
    public static readonly DateOnly Dia = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7));

    public static async Task<Cenario> CriarAsync(HttpClient api)
    {
        var servico = await (await api.PostarAsync("/api/servicos", new SalvarServico("Corte", null, 50m, 30))).LerAsync<ServicoDto>();
        var profissional = await (await api.PostarAsync("/api/profissionais",
            new SalvarProfissional($"Prof {Guid.NewGuid():N}"[..12], "67999990000", "#3366FF", 40, [servico.Id]))).LerAsync<ProfissionalDto>();

        foreach (var dia in Enum.GetValues<DayOfWeek>())
            await (await api.PostarAsync("/api/horarios",
                new SalvarHorarioTrabalho(profissional.Id, dia, new(9, 0), new(18, 0), new(12, 0), new(13, 0)))).LerAsync<HorarioTrabalhoDto>();

        var cliente = await (await api.PostarAsync("/api/clientes",
            new SalvarCliente("Maria Teste", "(67) 98888-7777", null, null, null))).LerAsync<ClienteDto>();

        return new Cenario(api, profissional, servico, cliente);
    }

    public static DateTime Hora(int hora, int minuto = 0) =>
        TimeZoneInfo.ConvertTimeToUtc(Dia.ToDateTime(new TimeOnly(hora, minuto)), _fuso);

    public Task<HttpResponseMessage> AgendarAsync(int hora, int minuto = 0, bool encaixe = false) =>
        Api.PostarAsync("/api/agendamentos", new NovoAgendamento(Cliente.Id, Profissional.Id, Hora(hora, minuto), [Servico.Id], encaixe));
}
