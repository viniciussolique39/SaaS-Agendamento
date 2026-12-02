using System.Reflection;
using AgendamentoLocal.Server.Dados;

namespace AgendamentoLocal.Server.Features.Sync;

/// <summary>
/// Mescla campo a campo: só os campos que o app alterou (os que têm versão) entram na disputa,
/// e vence a alteração mais recente. Os perdedores voltam para serem registrados na auditoria.
/// </summary>
public static class MesclaCampos
{
    public sealed record Perdedor(string Campo, object? ValorDoApp, object? ValorMantido);

    public static (bool Aplicou, List<Perdedor> Perdedores) Mesclar(EntidadeSincronizavel atual, EntidadeSincronizavel recebida)
    {
        var versoes = new Dictionary<string, DateTime>(atual.VersoesCampos);
        var perdedores = new List<Perdedor>();
        var aplicou = false;

        foreach (var (campo, quando) in recebida.VersoesCampos.Where(v => Disputavel(v.Key)))
        {
            if (atual.GetType().GetProperty(campo) is not { CanWrite: true } propriedade)
                continue;

            var (novo, antigo) = (propriedade.GetValue(recebida), propriedade.GetValue(atual));

            if (Equals(novo, antigo))
                continue;

            // Campo que o servidor nunca alterou não tem disputa: a edição do app vale mesmo com o relógio do celular atrasado.
            if (!versoes.TryGetValue(campo, out var noServidor) || quando >= noServidor)
                aplicou |= Aplicar(propriedade, atual, novo, versoes, campo, quando);
            else
                perdedores.Add(new Perdedor(campo, novo, antigo));
        }

        atual.VersoesCampos = versoes;
        return (aplicou, perdedores);
    }

    static bool Aplicar(PropertyInfo propriedade, EntidadeSincronizavel atual, object? valor, Dictionary<string, DateTime> versoes, string campo, DateTime quando)
    {
        propriedade.SetValue(atual, valor);
        versoes[campo] = quando;

        return true;
    }

    // Exclusão é tratada à parte (ela sempre prevalece); campos de controle nunca vêm do app.
    static bool Disputavel(string campo) =>
        !CamposControle.Contem(campo) && campo is not (nameof(EntidadeRastreavel.DeletedAt) or nameof(EntidadeRastreavel.DeletedBy));
}
