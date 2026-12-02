namespace AgendamentoLocal.Server.Dados;

/// <summary>Campos preenchidos pelo próprio sistema; não entram no diff da auditoria nem na versão por campo.</summary>
public static class CamposControle
{
    static readonly HashSet<string> _nomes =
    [
        nameof(EntidadeSincronizavel.Id),
        nameof(EntidadeSincronizavel.CreatedAt),
        nameof(EntidadeSincronizavel.CreatedBy),
        nameof(EntidadeSincronizavel.UpdatedAt),
        nameof(EntidadeSincronizavel.UpdatedBy),
        nameof(EntidadeSincronizavel.SyncVersion),
        nameof(EntidadeSincronizavel.OriginDeviceId),
        nameof(EntidadeSincronizavel.VersoesCampos),
        nameof(Dispositivo.UltimaSincronizacao)
    ];

    public static bool Contem(string campo) => _nomes.Contains(campo);
}
