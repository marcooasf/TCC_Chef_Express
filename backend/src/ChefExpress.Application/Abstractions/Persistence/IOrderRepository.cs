using ChefExpress.Domain.Orders;
using ChefExpress.Domain.Professionals;

namespace ChefExpress.Application.Abstractions.Persistence;

public interface IOrderRepository
{
    /// <summary>The order with the client, the professional (and their user) and the proposals, tracked; or null.</summary>
    Task<Order?> GetAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Orders where the user is the client or the professional, newest change first (read only).</summary>
    Task<IReadOnlyList<Order>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>The conversation of an order, oldest first.</summary>
    Task<IReadOnlyList<OrderMessage>> GetMessagesAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>True when the client already has an open order for this professional, day and period.</summary>
    Task<bool> HasOpenOrderAsync(Guid clientId, Guid professionalProfileId, DateOnly date, DayPeriods period,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Open orders (tracked) that compete with this one: same professional, day and period (<see cref="Order.CompetesWith"/>).
    /// Task 15 cancels them once this one is paid.
    /// </summary>
    Task<IReadOnlyList<Order>> ListCompetingOpenAsync(Order order, CancellationToken cancellationToken = default);

    void Add(Order order);
}
