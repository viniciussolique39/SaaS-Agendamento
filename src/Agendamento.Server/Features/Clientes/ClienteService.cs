using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Clientes;

namespace AgendamentoLocal.Server.Features.Clientes;

public sealed class ClienteService(AgendamentoDbContext db, UsuarioAtual usuario, TimeProvider relogio)
{
    public async Task<List<ClienteDto>> ListarAsync(string? busca, int limite = 50)
    {
        var consulta = db.Clientes.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(busca))
            consulta = Filtrar(consulta, busca.Trim());

        return await consulta
            .OrderBy(c => c.Nome)
            .Take(Math.Clamp(limite, 1, 500))
            .Select(c => ParaDto(c))
            .ToListAsync();
    }

    public async Task<ClienteDto?> ObterAsync(Guid id) =>
        (await db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id)) is { } c ? ParaDto(c) : null;

    public async Task<Resultado<ClienteDto>> CriarAsync(SalvarCliente dados)
    {
        var id = dados.Id ?? Guid.CreateVersion7();

        if (await db.IdEmUsoAsync<Cliente>(id))
            return DbContextExtensions.IdRepetido();

        var cliente = Aplicar(new Cliente { Id = id, Nome = "" }, dados);
        db.Clientes.Add(cliente);
        await db.SaveChangesAsync();

        return ParaDto(cliente);
    }

    public async Task<Resultado<ClienteDto>> AtualizarAsync(Guid id, SalvarCliente dados)
    {
        var cliente = await db.Clientes.FindAsync(id);

        if (cliente is null)
            return Erro.NaoEncontrado("Cliente não encontrado.");

        Aplicar(cliente, dados);
        await db.SaveChangesAsync();

        return ParaDto(cliente);
    }

    public async Task<Resultado<ClienteObservacaoDto>> AdicionarObservacaoAsync(Guid clienteId, NovaObservacao dados)
    {
        if (!await db.Clientes.AnyAsync(c => c.Id == clienteId))
            return Erro.NaoEncontrado("Cliente não encontrado.");

        var observacao = new ClienteObservacao
        {
            ClienteId = clienteId,
            Texto = dados.Texto.Trim(),
            AutorId = usuario.Id,
            Data = relogio.GetUtcNow().UtcDateTime
        };

        db.ClientesObservacoes.Add(observacao);
        await db.SaveChangesAsync();

        return new ClienteObservacaoDto(observacao.Id, observacao.Texto, usuario.Nome, observacao.Data);
    }

    static IQueryable<Cliente> Filtrar(IQueryable<Cliente> consulta, string busca)
    {
        var digitos = Telefone.Normalizar(busca);

        return digitos is { Length: >= 3 } && digitos.Length == busca.Count(char.IsDigit) && !busca.Any(char.IsLetter)
            ? consulta.Where(c => c.Telefone != null && c.Telefone.Contains(digitos))
            : consulta.Where(c => EF.Functions.Like(c.Nome, $"%{busca}%"));
    }

    static Cliente Aplicar(Cliente c, SalvarCliente dados)
    {
        c.Nome = dados.Nome.Trim();
        c.Telefone = Telefone.Normalizar(dados.Telefone);
        c.Email = string.IsNullOrWhiteSpace(dados.Email) ? null : dados.Email.Trim().ToLowerInvariant();
        c.Nascimento = dados.Nascimento;
        c.Observacoes = dados.Observacoes?.Trim();

        return c;
    }

    public static ClienteDto ParaDto(Cliente c) => new(c.Id, c.Nome, c.Telefone, c.Email, c.Nascimento, c.Observacoes);
}
