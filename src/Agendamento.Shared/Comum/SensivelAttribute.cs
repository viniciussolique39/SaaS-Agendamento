namespace AgendamentoLocal.Shared.Comum;

/// <summary>Marca propriedades cujo valor nunca pode aparecer na auditoria nem nos logs.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SensivelAttribute : Attribute;
