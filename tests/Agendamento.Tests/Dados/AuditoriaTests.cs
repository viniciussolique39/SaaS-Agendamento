using System.Text.Json;
using AgendamentoLocal.Tests.Infra;

namespace AgendamentoLocal.Tests.Dados;

public sealed class AuditoriaTests : IDisposable
{
    readonly BancoDeTeste _banco = new();
    readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Criar_RegistraQuemOndeEOsValores()
    {
        var cliente = await _banco.GravarAsync(new Cliente { Nome = "Carla", Telefone = "67999990000" });

        var registro = Assert.Single(await _banco.AuditoriaDeAsync(cliente.Id));

        Assert.Equal(AcaoAuditoria.Criou, registro.Acao);
        Assert.Equal(nameof(Cliente), registro.Entidade);
        Assert.Equal(OrigemAuditoria.Web, registro.Origem);
        Assert.Equal(_banco.Auditoria.UsuarioId, registro.UsuarioId);
        Assert.Equal("192.168.0.10", registro.Ip);
        Assert.Null(registro.Antes);
        Assert.Equal("67999990000", Ler(registro.Depois, nameof(Cliente.Telefone)));
    }

    [Fact]
    public async Task Alterar_RegistraSomenteOsCamposQueMudaram()
    {
        var cliente = await _banco.GravarAsync(new Cliente { Nome = "Diego", Telefone = "67911110000" });
        await AlterarAsync(cliente.Id, c => c.Telefone = "67922220000");

        var alteracao = (await _banco.AuditoriaDeAsync(cliente.Id)).Last();

        Assert.Equal(AcaoAuditoria.Alterou, alteracao.Acao);
        Assert.Equal("67911110000", Ler(alteracao.Antes, nameof(Cliente.Telefone)));
        Assert.Equal("67922220000", Ler(alteracao.Depois, nameof(Cliente.Telefone)));
        Assert.Null(Ler(alteracao.Depois, nameof(Cliente.Nome)));
    }

    [Fact]
    public async Task GravarSemMudancaReal_NaoGeraAuditoria()
    {
        var cliente = await _banco.GravarAsync(new Cliente { Nome = "Eva" });
        await AlterarAsync(cliente.Id, c => c.Nome = "Eva");

        Assert.Single(await _banco.AuditoriaDeAsync(cliente.Id));
    }

    [Fact]
    public async Task ExcluirERestaurar_RegistramAsAcoes()
    {
        var cliente = await _banco.GravarAsync(new Cliente { Nome = "Fábio" });
        await AlterarAsync(cliente.Id, c => c.DeletedAt = DateTime.UtcNow);
        await AlterarAsync(cliente.Id, c => c.DeletedAt = null);

        var acoes = (await _banco.AuditoriaDeAsync(cliente.Id)).Select(a => a.Acao);

        Assert.Equal([AcaoAuditoria.Criou, AcaoAuditoria.Excluiu, AcaoAuditoria.Restaurou], acoes);
    }

    [Fact]
    public async Task CampoSensivel_NuncaApareceNaAuditoria()
    {
        var usuario = await _banco.GravarAsync(new Usuario { Nome = "Gil", Login = "gil", SenhaHash = "hash-secreto" });

        await using (var db = _banco.NovoContexto())
        {
            (await db.Usuarios.SingleAsync(_ct)).SenhaHash = "outro-hash-secreto";
            await db.SaveChangesAsync(_ct);
        }

        var registros = await _banco.AuditoriaDeAsync(usuario.Id);

        Assert.Equal(2, registros.Count);
        Assert.All(registros, r => Assert.DoesNotContain("secreto", $"{r.Antes}{r.Depois}"));
        Assert.Equal("***", Ler(registros[1].Depois, nameof(Usuario.SenhaHash)));
    }

    [Fact]
    public async Task AlterarRegistroDeAuditoria_LancaExcecao()
    {
        var cliente = await _banco.GravarAsync(new Cliente { Nome = "Helena" });

        await using var db = _banco.NovoContexto();
        var registro = await db.AuditLogs.SingleAsync(a => a.RegistroId == cliente.Id.ToString(), _ct);
        registro.Acao = AcaoAuditoria.Excluiu;

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(_ct));
    }

    [Fact]
    public async Task ApagarAuditoriaPorSql_EBloqueadoPeloBanco()
    {
        await _banco.GravarAsync(new Cliente { Nome = "Igor" });

        await using var db = _banco.NovoContexto();

        await Assert.ThrowsAnyAsync<Exception>(() => db.Database.ExecuteSqlRawAsync("DELETE FROM AuditLogs", _ct));
        Assert.True(await db.AuditLogs.AnyAsync(_ct));
    }

    async Task AlterarAsync(Guid clienteId, Action<Cliente> alteracao)
    {
        await using var db = _banco.NovoContexto();
        var cliente = await db.Clientes.IgnoreQueryFilters().SingleAsync(c => c.Id == clienteId, _ct);

        alteracao(cliente);
        _banco.Relogio.Avancar(TimeSpan.FromMinutes(1));
        await db.SaveChangesAsync(_ct);
    }

    static string? Ler(string? json, string campo) =>
        json is not null && JsonDocument.Parse(json).RootElement.TryGetProperty(campo, out var valor)
            ? valor.ToString()
            : null;

    public void Dispose() => _banco.Dispose();
}
