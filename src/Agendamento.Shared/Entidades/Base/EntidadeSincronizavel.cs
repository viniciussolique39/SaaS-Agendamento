namespace AgendamentoLocal.Shared.Entidades.Base;

public abstract class EntidadeSincronizavel : EntidadeRastreavel
{
    public long SyncVersion { get; set; }
    public Guid? OriginDeviceId { get; set; }

    // Quando cada campo mudou pela última vez: permite que, num conflito de sincronização,
    // vença a alteração mais recente campo a campo, e não o registro inteiro.
    public Dictionary<string, DateTime> VersoesCampos { get; set; } = [];
}
