using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Negocio;

namespace AgendamentoLocal.Server.Features.Negocios;

public sealed class NegocioService(AgendamentoDbContext db)
{
    public async Task<NegocioDto> ObterAsync() => ParaDto(await db.Negocios.AsNoTracking().FirstAsync());

    public async Task<Resultado<NegocioDto>> AtualizarAsync(SalvarNegocio dados)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(dados.FusoHorario, out _))
            return Erro.Validacao("Fuso horário desconhecido. Use o formato America/Campo_Grande.");

        var negocio = await db.Negocios.FirstAsync();
        negocio.Nome = dados.Nome.Trim();
        negocio.Telefone = Telefone.Normalizar(dados.Telefone);
        negocio.Endereco = dados.Endereco?.Trim();
        negocio.FusoHorario = dados.FusoHorario;
        negocio.IntervaloSincronizacaoMinutos = dados.IntervaloSincronizacaoMinutos;
        await db.SaveChangesAsync();

        return ParaDto(negocio);
    }

    public static IReadOnlyList<string> FusosBrasileiros =>
    [
        FusoHorarioNegocio.Padrao, "America/Sao_Paulo", "America/Cuiaba", "America/Manaus", "America/Porto_Velho",
        "America/Rio_Branco", "America/Belem", "America/Fortaleza", "America/Recife", "America/Bahia", "America/Noronha"
    ];

    static NegocioDto ParaDto(Negocio n) => new(n.Nome, n.Telefone, n.Endereco, n.FusoHorario, n.IntervaloSincronizacaoMinutos, n.ServerId);
}
