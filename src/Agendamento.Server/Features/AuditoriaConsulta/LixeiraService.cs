using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Auditoria;

namespace AgendamentoLocal.Server.Features.AuditoriaConsulta;

/// <summary>Registros excluídos (exclusão lógica) que o Administrador pode restaurar.</summary>
public sealed class LixeiraService(AgendamentoDbContext db, ExclusaoService exclusao)
{
    public async Task<List<ItemExcluido>> ListarAsync() =>
    [
        .. (await Excluidos(db.Clientes, c => c.Nome)).Select(i => i with { Tipo = "Cliente" }),
        .. (await Excluidos(db.Servicos, s => s.Nome)).Select(i => i with { Tipo = "Serviço" }),
        .. (await Excluidos(db.Profissionais, p => p.Nome)).Select(i => i with { Tipo = "Profissional" }),
        .. (await Excluidos(db.Produtos, p => p.Nome)).Select(i => i with { Tipo = "Produto" }),
        .. (await Excluidos(db.Usuarios, u => u.Nome)).Select(i => i with { Tipo = "Usuário" }),
        .. (await Excluidos(db.Bloqueios, b => b.Motivo)).Select(i => i with { Tipo = "Bloqueio" })
    ];

    public Task<Resultado<Guid>> RestaurarAsync(string tipo, Guid id) => tipo switch
    {
        "Cliente" => exclusao.RestaurarAsync<Cliente>(id),
        "Serviço" => exclusao.RestaurarAsync<Servico>(id),
        "Profissional" => exclusao.RestaurarAsync<Profissional>(id),
        "Produto" => exclusao.RestaurarAsync<Produto>(id),
        "Usuário" => exclusao.RestaurarAsync<Usuario>(id),
        "Bloqueio" => exclusao.RestaurarAsync<Bloqueio>(id),
        _ => Task.FromResult<Resultado<Guid>>(Erro.Validacao("Tipo de registro desconhecido."))
    };

    static async Task<List<ItemExcluido>> Excluidos<T>(DbSet<T> conjunto, Func<T, string> descrever) where T : EntidadeRastreavel =>
        [.. (await conjunto.IgnoreQueryFilters().AsNoTracking().Where(e => e.DeletedAt != null).OrderByDescending(e => e.DeletedAt).Take(200).ToListAsync())
            .Select(e => new ItemExcluido("", e.Id, descrever(e), e.DeletedAt!.Value))];
}
