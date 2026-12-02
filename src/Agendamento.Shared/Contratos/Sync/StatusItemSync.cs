namespace AgendamentoLocal.Shared.Contratos.Sync;

public enum StatusItemSync
{
    // Gravado no servidor (inteiro ou campo a campo).
    Aplicado,

    // Nada a fazer: o servidor já tinha esta versão (reenvio do mesmo lote).
    Ignorado,

    // Aceito, mas há algo para a recepção resolver (choque de horário, exclusão x edição, campo perdedor).
    Conflito,

    // Recusado (sem permissão, dados inválidos ou referência inexistente).
    Rejeitado
}
