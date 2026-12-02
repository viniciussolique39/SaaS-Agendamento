namespace AgendamentoLocal.Mobile.Dados;

/// <summary>Usuário e dispositivo recebidos no pareamento. Antes de parear, o app funciona como "Recepção".</summary>
public sealed class SessaoLocal
{
    public Guid? UsuarioId { get; set; }
    public string? UsuarioNome { get; set; }
    public PerfilUsuario Perfil { get; set; } = PerfilUsuario.Recepcao;
    public Guid? ProfissionalId { get; set; }
    public Guid? DispositivoId { get; set; }

    public bool VeSomenteAPropriaAgenda => Perfil == PerfilUsuario.Profissional && ProfissionalId is not null;
}
