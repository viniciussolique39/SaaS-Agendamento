using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Shared.Contratos.Clientes;

namespace AgendamentoLocal.Mobile.Servicos;

public sealed class ClientesLocais(FabricaBanco fabrica, SessaoLocal sessao, TimeProvider relogio)
{
    public async Task<List<ClienteDto>> ListarAsync(string? busca, int limite = 100)
    {
        await using var banco = fabrica.Criar();
        var consulta = banco.Clientes.AsNoTracking();
        var digitos = Telefone.Normalizar(busca);

        if (!string.IsNullOrWhiteSpace(busca))
            consulta = digitos is { Length: >= 3 } && !busca.Any(char.IsLetter)
                ? consulta.Where(c => c.Telefone != null && c.Telefone.Contains(digitos))
                : consulta.Where(c => EF.Functions.Like(c.Nome, $"%{busca.Trim()}%"));

        return await consulta.OrderBy(c => c.Nome).Take(limite)
            .Select(c => new ClienteDto(c.Id, c.Nome, c.Telefone, c.Email, c.Nascimento, c.Observacoes)).ToListAsync();
    }

    public async Task<Resultado<ClienteDto>> SalvarAsync(Guid? id, SalvarCliente dados)
    {
        if (Validacao.PrimeiroErro(dados) is { } mensagem)
            return Erro.Validacao(mensagem);

        await using var banco = fabrica.Criar();
        var cliente = id is { } existente ? await banco.Clientes.FindAsync(existente) : null;

        if (id is not null && cliente is null)
            return Erro.NaoEncontrado("Cliente não encontrado.");

        cliente ??= banco.Clientes.Add(new Cliente { Nome = "" }).Entity;
        cliente.Nome = dados.Nome.Trim();
        cliente.Telefone = Telefone.Normalizar(dados.Telefone);
        cliente.Email = string.IsNullOrWhiteSpace(dados.Email) ? null : dados.Email.Trim().ToLowerInvariant();
        cliente.Nascimento = dados.Nascimento;
        cliente.Observacoes = dados.Observacoes?.Trim();
        await banco.SaveChangesAsync();

        return new ClienteDto(cliente.Id, cliente.Nome, cliente.Telefone, cliente.Email, cliente.Nascimento, cliente.Observacoes);
    }

    public async Task<Resultado<Guid>> AdicionarObservacaoAsync(Guid clienteId, string texto)
    {
        if (Validacao.PrimeiroErro(new NovaObservacao(texto)) is { } mensagem)
            return Erro.Validacao(mensagem);

        await using var banco = fabrica.Criar();
        var observacao = new ClienteObservacao { ClienteId = clienteId, Texto = texto.Trim(), AutorId = sessao.UsuarioId, Data = relogio.GetUtcNow().UtcDateTime };
        banco.ClientesObservacoes.Add(observacao);
        await banco.SaveChangesAsync();

        return observacao.Id;
    }
}
