namespace ChefExpress.Domain.Orders;

public enum ProposalStatus
{
    /// <summary>Waiting for the client.</summary>
    Pending,
    Accepted,
    /// <summary>The client rejected it; the professional may send another one.</summary>
    Rejected,
    /// <summary>The order was declined or cancelled while this proposal was still pending.</summary>
    Closed,
}
