using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Comum;

namespace AgendamentoLocal.Server.Demonstracao;

/// <summary>
/// Popula o banco com um negócio fictício: profissionais, serviços, expedientes, clientes
/// e 3 meses de agendamentos (2 para trás, 1 para frente). Uso: Agendamento.Server --popular-demo
/// </summary>
public sealed class GeradorDemonstracao(AgendamentoDbContext db, ILogger<GeradorDemonstracao> logger)
{
    const string SenhaDemo = "demo123";

    readonly Random _sorteio = new(2026);

    public async Task PopularAsync()
    {
        if (await db.Clientes.AnyAsync())
        {
            logger.LogWarning("O banco já tem clientes; a demonstração não foi gerada para não misturar dados.");
            return;
        }

        await ConfigurarNegocioAsync();
        var servicos = await CriarServicosAsync();
        var profissionais = await CriarProfissionaisAsync(servicos);
        var clientes = await CriarClientesAsync();
        var total = await CriarAgendamentosAsync(profissionais, servicos, clientes);

        logger.LogInformation("Demonstração criada: {Profissionais} profissionais, {Clientes} clientes, {Agendamentos} agendamentos.",
            profissionais.Count, clientes.Count, total);
    }

    async Task ConfigurarNegocioAsync()
    {
        var negocio = await db.Negocios.FirstAsync();
        negocio.Nome = "Barbearia Navalha de Ouro";
        negocio.Telefone = "6733330000";
        negocio.Endereco = "Rua das Palmeiras, 123 - Centro, Campo Grande/MS";

        db.Usuarios.Add(NovoUsuario("Recepção", "recepcao", PerfilUsuario.Recepcao, null));
        await db.SaveChangesAsync();
    }

    async Task<List<Servico>> CriarServicosAsync()
    {
        List<Servico> servicos = [.. NomesDemonstracao.Servicos.Select(s =>
            new Servico { Nome = s.Nome, Preco = s.Preco, DuracaoMinutos = s.Duracao, Descricao = s.Descricao })];

        db.Servicos.AddRange(servicos);
        db.Produtos.AddRange(NomesDemonstracao.Produtos.Select(p => new Produto { Nome = p.Nome, Preco = p.Preco }));
        await db.SaveChangesAsync();

        return servicos;
    }

    async Task<List<Profissional>> CriarProfissionaisAsync(List<Servico> servicos)
    {
        List<Profissional> profissionais = [.. NomesDemonstracao.Profissionais.Select(p =>
            new Profissional { Nome = p.Nome, Cor = p.Cor, ComissaoPercentual = p.Comissao, Telefone = Telefone() })];

        db.Profissionais.AddRange(profissionais);

        foreach (var profissional in profissionais)
        {
            db.ProfissionaisServicos.AddRange(servicos.Select(s => new ProfissionalServico { ProfissionalId = profissional.Id, ServicoId = s.Id }));
            db.HorariosTrabalho.AddRange(Expediente(profissional.Id));
            db.Usuarios.Add(NovoUsuario(profissional.Nome, profissional.Nome.Split(' ')[0].ToLowerInvariant(), PerfilUsuario.Profissional, profissional.Id));
        }

        await db.SaveChangesAsync();
        return profissionais;
    }

    async Task<List<Cliente>> CriarClientesAsync()
    {
        List<Cliente> clientes = [.. Enumerable.Range(0, 80).Select(_ => NovoCliente())];

        db.Clientes.AddRange(clientes);
        await db.SaveChangesAsync();

        return clientes;
    }

    async Task<int> CriarAgendamentosAsync(List<Profissional> profissionais, List<Servico> servicos, List<Cliente> clientes)
    {
        var fuso = FusoHorarioNegocio.Converter(FusoHorarioNegocio.Padrao);
        var hoje = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, fuso));
        var fixos = clientes.Take(25).ToList();
        var total = 0;

        for (var dia = hoje.AddDays(-60); dia <= hoje.AddDays(30); dia = dia.AddDays(1))
        {
            if (dia.DayOfWeek is DayOfWeek.Sunday or DayOfWeek.Monday)
                continue;

            foreach (var profissional in profissionais)
                total += GerarDia(dia, hoje, profissional, servicos, _sorteio.NextDouble() < .6 ? fixos : clientes, fuso);

            await db.SaveChangesAsync();
        }

        return total;
    }

    int GerarDia(DateOnly dia, DateOnly hoje, Profissional profissional, List<Servico> servicos, List<Cliente> clientes, TimeZoneInfo fuso)
    {
        var quantidade = 0;
        var hora = new TimeOnly(9, 0);

        while (hora < new TimeOnly(18, 30))
        {
            var servico = Sortear(servicos.Take(6).ToList());
            var fim = hora.AddMinutes(servico.DuracaoMinutos);

            if (fim > new TimeOnly(12, 0) && hora < new TimeOnly(13, 0))
            {
                hora = new TimeOnly(13, 0);
                continue;
            }

            if (_sorteio.NextDouble() < .72)
            {
                CriarAgendamento(dia, hora, hoje, profissional, servico, Sortear(clientes), fuso);
                quantidade++;
            }

            hora = fim;
        }

        return quantidade;
    }

    void CriarAgendamento(DateOnly dia, TimeOnly hora, DateOnly hoje, Profissional profissional, Servico servico, Cliente cliente, TimeZoneInfo fuso)
    {
        var inicio = TimeZoneInfo.ConvertTimeToUtc(dia.ToDateTime(hora), fuso);
        var status = StatusPara(dia, hoje);
        var agendamento = new Agendamento
        {
            ClienteId = cliente.Id,
            ProfissionalId = profissional.Id,
            Inicio = inicio,
            Fim = inicio.AddMinutes(servico.DuracaoMinutos),
            Status = status,
            ValorTotal = servico.Preco,
            MotivoCancelamento = status == StatusAgendamento.Cancelado ? "Cliente desmarcou pelo WhatsApp" : null
        };

        db.Agendamentos.Add(agendamento);
        db.AgendamentosServicos.Add(new AgendamentoServico { AgendamentoId = agendamento.Id, ServicoId = servico.Id, Preco = servico.Preco, DuracaoMinutos = servico.DuracaoMinutos });

        if (status == StatusAgendamento.Concluido)
            Pagar(agendamento, servico);
    }

    void Pagar(Agendamento agendamento, Servico servico)
    {
        var comanda = new Comanda
        {
            AgendamentoId = agendamento.Id,
            ClienteId = agendamento.ClienteId,
            ProfissionalId = agendamento.ProfissionalId,
            Status = StatusComanda.Fechada,
            Total = servico.Preco
        };

        db.Comandas.Add(comanda);
        db.ComandasItens.Add(new ComandaItem { ComandaId = comanda.Id, Tipo = TipoItemComanda.Servico, ItemId = servico.Id, Descricao = servico.Nome, PrecoUnitario = servico.Preco, ProfissionalId = agendamento.ProfissionalId });
        db.Pagamentos.Add(new Pagamento { ComandaId = comanda.Id, Valor = servico.Preco, Forma = Sortear([FormaPagamento.Pix, FormaPagamento.Pix, FormaPagamento.CartaoDebito, FormaPagamento.CartaoCredito, FormaPagamento.Dinheiro]), Data = agendamento.Fim });
    }

    StatusAgendamento StatusPara(DateOnly dia, DateOnly hoje)
    {
        var chance = _sorteio.NextDouble();

        if (dia >= hoje)
            return chance < .45 ? StatusAgendamento.Confirmado : chance < .95 ? StatusAgendamento.Agendado : StatusAgendamento.Cancelado;

        return chance < .86 ? StatusAgendamento.Concluido : chance < .93 ? StatusAgendamento.Cancelado : StatusAgendamento.Faltou;
    }

    static IEnumerable<HorarioTrabalho> Expediente(Guid profissionalId) =>
        new[] { DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday }
            .Select(dia => new HorarioTrabalho
            {
                ProfissionalId = profissionalId,
                DiaSemana = dia,
                Inicio = new(9, 0),
                Fim = dia == DayOfWeek.Saturday ? new(17, 0) : new(19, 0),
                IntervaloInicio = new(12, 0),
                IntervaloFim = new(13, 0)
            });

    Cliente NovoCliente()
    {
        var nome = $"{Sortear(NomesDemonstracao.Nomes)} {Sortear(NomesDemonstracao.Sobrenomes)}";

        return new Cliente
        {
            Nome = nome,
            Telefone = Telefone(),
            Email = _sorteio.NextDouble() < .5 ? $"{nome.Split(' ')[0].ToLowerInvariant()}{_sorteio.Next(10, 99)}@exemplo.com.br" : null,
            Nascimento = new DateOnly(_sorteio.Next(1965, 2010), _sorteio.Next(1, 13), _sorteio.Next(1, 29)),
            Observacoes = _sorteio.NextDouble() < .2 ? Sortear(NomesDemonstracao.Observacoes) : null
        };
    }

    static Usuario NovoUsuario(string nome, string login, PerfilUsuario perfil, Guid? profissionalId) => new()
    {
        Nome = nome,
        Login = login,
        SenhaHash = BCrypt.Net.BCrypt.HashPassword(SenhaDemo),
        Perfil = perfil,
        ProfissionalId = profissionalId
    };

    string Telefone() => $"679{_sorteio.Next(8100, 9999)}{_sorteio.Next(1000, 9999)}";

    T Sortear<T>(IReadOnlyList<T> itens) => itens[_sorteio.Next(itens.Count)];
}
