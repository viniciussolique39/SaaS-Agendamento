using AgendamentoLocal.Shared.Contratos.Servicos;

namespace AgendamentoLocal.Server.Features.Servicos;

public static class ServicoMapeamento
{
    public static ServicoDto ParaDto(this Servico s) => new(s.Id, s.Nome, s.Descricao, s.Preco, s.DuracaoMinutos, s.Ativo);

    public static Servico Aplicar(this Servico s, SalvarServico dados)
    {
        s.Nome = dados.Nome.Trim();
        s.Descricao = dados.Descricao?.Trim();
        s.Preco = dados.Preco;
        s.DuracaoMinutos = dados.DuracaoMinutos;
        s.Ativo = dados.Ativo;

        return s;
    }
}
