using ChefExpress.Application.Common;
using ChefExpress.Domain.Users;

namespace ChefExpress.Application.Orders;

/// <summary>Orders, conversation and proposals (task 13). Always about the logged-in user's own orders.</summary>
public interface IOrderService
{
    Task<Result<OrderResponse>> CreateAsync(Guid userId, CreateOrderRequest request, CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<OrderSummaryResponse>>> ListAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<OrderResponse>> GetAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<OrderMessageResponse>>> GetMessagesAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default);

    Task<Result<OrderMessageResponse>> SendMessageAsync(Guid userId, Guid orderId, SendMessageRequest request, CancellationToken cancellationToken = default);

    Task<Result<OrderResponse>> SendProposalAsync(Guid userId, Guid orderId, SendProposalRequest request, CancellationToken cancellationToken = default);

    Task<Result<OrderResponse>> AcceptProposalAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default);

    Task<Result<OrderResponse>> RejectProposalAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Task 15: the client pays (simulated) for the accepted proposal. Books the order's period in the agenda and
    /// cancels the other open orders for the same professional, day and period.
    /// </summary>
    Task<Result<OrderResponse>> PayAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Task 16: the professional says the service was done (from the order's day on).</summary>
    Task<Result<OrderResponse>> MarkDeliveredAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Task 16: the client confirms the service was done; the review opens.</summary>
    Task<Result<OrderResponse>> CompleteAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Task 16: the client rates the completed order, once.</summary>
    Task<Result<OrderResponse>> ReviewAsync(Guid userId, Guid orderId, ReviewRequest request, CancellationToken cancellationToken = default);

    Task<Result<OrderResponse>> DeclineAsync(Guid userId, Guid orderId, CloseOrderRequest? request, CancellationToken cancellationToken = default);

    Task<Result<OrderResponse>> CancelAsync(Guid userId, Guid orderId, CloseOrderRequest? request, CancellationToken cancellationToken = default);

    /// <summary>The fee of the caller's side (client or professional), for the preview on the screen.</summary>
    ServiceFeeResponse GetServiceFee(UserRole role);
}
