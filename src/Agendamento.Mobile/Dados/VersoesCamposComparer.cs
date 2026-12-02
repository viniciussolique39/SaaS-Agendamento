using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace AgendamentoLocal.Mobile.Dados;

public sealed class VersoesCamposComparer() : ValueComparer<Dictionary<string, DateTime>>(
    (a, b) => a!.Count == b!.Count && !a.Except(b).Any(),
    versoes => versoes.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.Key, item.Value)),
    versoes => new Dictionary<string, DateTime>(versoes));
