namespace ChefExpress.Domain.Orders;

/// <summary>Where an order is in the flow agreed in docs/tarefa-12/passo-1-status-e-tabelas.md.</summary>
public enum OrderStatus
{
    /// <summary>Aguardando proposta: just created, or the client rejected the last proposal.</summary>
    AwaitingProposal,
    /// <summary>Proposta enviada: the client accepts or rejects it.</summary>
    ProposalSent,
    /// <summary>Aguardando pagamento: the client accepted the proposal (task 15 pays).</summary>
    AwaitingPayment,
    /// <summary>Confirmado: paid, and the day is booked in the professional's agenda.</summary>
    Confirmed,
    /// <summary>Realizado, aguardando o cliente: the professional says the service was done.</summary>
    Delivered,
    /// <summary>Concluído (final): the client confirmed; the review opens (task 16).</summary>
    Completed,
    /// <summary>Recusado pelo profissional (final).</summary>
    Declined,
    /// <summary>Cancelado (final): by the client before paying, or another client paid for the same day.</summary>
    Cancelled,
}
