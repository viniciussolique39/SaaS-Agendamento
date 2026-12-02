using AgendamentoLocal.Server.Components.Pages.Agenda;
using AgendamentoLocal.Server.Portal;
using AgendamentoLocal.Shared.Contratos.Servicos;

namespace AgendamentoLocal.Tests.Portal;

public sealed class PortalTests
{
    static readonly DateTime _base = new(2026, 12, 2, 13, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void AgendamentosSobrepostos_FicamLadoALado()
    {
        Guid a = Guid.NewGuid(), b = Guid.NewGuid(), c = Guid.NewGuid();

        var posicoes = PosicaoItem.Distribuir([(a, _base, _base.AddMinutes(30)), (b, _base.AddMinutes(15), _base.AddMinutes(45)), (c, _base.AddHours(2), _base.AddHours(3))]);

        Assert.Equal((0, 2), posicoes[a]);
        Assert.Equal((1, 2), posicoes[b]);
        Assert.Equal((0, 1), posicoes[c]);
    }

    [Fact]
    public void Validacao_UsaAsMesmasMensagensDaApi()
    {
        Assert.Equal("Informe o nome do serviço.", Validacao.PrimeiroErro(new SalvarServico("", null, 10, 30)));
        Assert.Null(Validacao.PrimeiroErro(new SalvarServico("Corte", null, 10, 30)));
    }
}
