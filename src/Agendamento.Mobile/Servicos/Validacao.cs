using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Mobile.Servicos;

/// <summary>As mesmas regras de validação dos contratos da API, aplicadas offline.</summary>
public static class Validacao
{
    public static string? PrimeiroErro(object dados)
    {
        var erros = new List<ValidationResult>();
        Validator.TryValidateObject(dados, new ValidationContext(dados), erros, validateAllProperties: true);

        return erros.FirstOrDefault()?.ErrorMessage;
    }
}
