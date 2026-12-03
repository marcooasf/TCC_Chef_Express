using ChefExpress.Application.Abstractions.Persistence;
using ChefExpress.Domain.Orders;
using ChefExpress.Domain.Professionals;

using Microsoft.EntityFrameworkCore;

namespace ChefExpress.Infrastructure.Persistence.Repositories;

internal sealed class OrderRepository(AppDbContext db) : IOrderRepository
{
    private static readonly OrderStatus[] OpenStatuses =
        [OrderStatus.AwaitingProposal, OrderStatus.ProposalSent, OrderStatus.AwaitingPayment];

    // Tracked: the service changes the order and saves. Messages are not loaded (new ones are just added).
    public Task<Order?> GetAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        db.Orders
            .Include(o => o.Client)
            .Include(o => o.Professional).ThenInclude(p => p.User)
            .Include(o => o.Proposals)
            .Include(o => o.Review)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

    public async Task<IReadOnlyList<Order>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await db.Orders.AsNoTracking()
            .Include(o => o.Client)
            .Include(o => o.Professional).ThenInclude(p => p.User)
            .Where(o => o.ClientId == userId || o.Professional.UserId == userId)
            .OrderByDescending(o => o.UpdatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OrderMessage>> GetMessagesAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        await db.Set<OrderMessage>().AsNoTracking()
            .Where(m => m.OrderId == orderId)
            .OrderBy(m => m.SentAt)
            .ToListAsync(cancellationToken);

    public Task<bool> HasOpenOrderAsync(Guid clientId, Guid professionalProfileId, DateOnly date, DayPeriods period,
        CancellationToken cancellationToken = default) =>
        db.Orders.AnyAsync(o => o.ClientId == clientId && o.ProfessionalProfileId == professionalProfileId
            && o.Date == date && o.Period == period && OpenStatuses.Contains(o.Status), cancellationToken);

    public async Task<IReadOnlyList<Order>> ListCompetingOpenAsync(Order order, CancellationToken cancellationToken = default) =>
        await db.Orders
            .Where(o => o.Id != order.Id && o.ProfessionalProfileId == order.ProfessionalProfileId
                && o.Date == order.Date && o.Period == order.Period && OpenStatuses.Contains(o.Status))
            .ToListAsync(cancellationToken);

    public void Add(Order order) => db.Orders.Add(order);
}
