using AgendamentoLocal.Mobile.Dados;

namespace AgendamentoLocal.Mobile.Sincronizacao;

/// <summary>Servidor pareado e progresso da sincronização, guardados na tabela de estado do banco local.</summary>
public sealed record ConfiguracaoSync(
    string? Url, Guid? ServerId, Guid? DispositivoId, Guid? UsuarioId, string? UsuarioNome, PerfilUsuario Perfil, Guid? ProfissionalId,
    string? Negocio, long UltimaVersao, DateTime? UltimaSincronizacao, int IntervaloMinutos, string DeviceId)
{
    public bool Pareado => ServerId is not null && Url is not null;

    public static async Task<ConfiguracaoSync> LerAsync(FabricaBanco fabrica)
    {
        await using var banco = fabrica.Criar();
        var v = await banco.Estado.AsNoTracking().ToDictionaryAsync(e => e.Chave, e => e.Valor);

        return new ConfiguracaoSync(
            v.GetValueOrDefault(nameof(Url)), Guid(v, nameof(ServerId)), Guid(v, nameof(DispositivoId)), Guid(v, nameof(UsuarioId)),
            v.GetValueOrDefault(nameof(UsuarioNome)), Enum.TryParse<PerfilUsuario>(v.GetValueOrDefault(nameof(Perfil)), out var p) ? p : PerfilUsuario.Recepcao,
            Guid(v, nameof(ProfissionalId)), v.GetValueOrDefault(nameof(Negocio)), long.TryParse(v.GetValueOrDefault(nameof(UltimaVersao)), out var versao) ? versao : 0,
            DateTime.TryParse(v.GetValueOrDefault(nameof(UltimaSincronizacao)), null, System.Globalization.DateTimeStyles.RoundtripKind, out var d) ? d : null,
            int.TryParse(v.GetValueOrDefault(nameof(IntervaloMinutos)), out var i) ? i : 5,
            v.GetValueOrDefault(nameof(DeviceId)) ?? System.Guid.NewGuid().ToString());
    }

    public async Task GravarAsync(FabricaBanco fabrica)
    {
        await using var banco = fabrica.Criar();
        var valores = new Dictionary<string, string?>
        {
            [nameof(Url)] = Url,
            [nameof(ServerId)] = ServerId?.ToString(),
            [nameof(DispositivoId)] = DispositivoId?.ToString(),
            [nameof(UsuarioId)] = UsuarioId?.ToString(),
            [nameof(UsuarioNome)] = UsuarioNome,
            [nameof(Perfil)] = Perfil.ToString(),
            [nameof(ProfissionalId)] = ProfissionalId?.ToString(),
            [nameof(Negocio)] = Negocio,
            [nameof(UltimaVersao)] = UltimaVersao.ToString(),
            [nameof(UltimaSincronizacao)] = UltimaSincronizacao?.ToString("O"),
            [nameof(IntervaloMinutos)] = IntervaloMinutos.ToString(),
            [nameof(DeviceId)] = DeviceId
        };

        var existentes = await banco.Estado.ToDictionaryAsync(e => e.Chave);
        foreach (var (chave, valor) in valores)
        {
            if (existentes.TryGetValue(chave, out var estado))
                estado.Valor = valor;
            else
                banco.Estado.Add(new EstadoLocal { Chave = chave, Valor = valor });
        }

        await banco.SaveChangesAsync();
    }

    public void AplicarNa(SessaoLocal sessao)
    {
        sessao.UsuarioId = UsuarioId;
        sessao.UsuarioNome = UsuarioNome;
        sessao.Perfil = Perfil;
        sessao.ProfissionalId = ProfissionalId;
        sessao.DispositivoId = DispositivoId;
    }

    static Guid? Guid(Dictionary<string, string?> valores, string chave) =>
        System.Guid.TryParse(valores.GetValueOrDefault(chave), out var id) ? id : null;
}
