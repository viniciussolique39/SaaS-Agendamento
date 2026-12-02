using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Server.Portal;

/// <summary>Aplica no portal as mesmas regras de validação dos contratos da API.</summary>
public static class Validacao
{
    public static string? PrimeiroErro(object dados)
    {
        var erros = new List<ValidationResult>();
        Validator.TryValidateObject(dados, new ValidationContext(dados), erros, validateAllProperties: true);

        return erros.FirstOrDefault()?.ErrorMessage;
    }
}
