using ChefExpress.Application.Abstractions.Persistence;
using ChefExpress.Application.Common;
using ChefExpress.Application.Professionals;
using ChefExpress.Domain.Orders;
using ChefExpress.Domain.Users;

namespace ChefExpress.Application.Orders;

/// <summary>
/// Tasks 13 and 15. The status rules live in <see cref="Order"/>; this service checks them first (the Can... members)
/// to answer with a Portuguese error instead of letting the Domain throw.
/// </summary>
internal sealed class OrderService(
    IOrderRepository orders,
    IUserRepository users,
    IProfessionalProfileRepository profiles,
    IUnitOfWork unitOfWork,
    ServiceFeeRule feeRule,
    TimeProvider clock) : IOrderService
{
    public async Task<Result<OrderResponse>> CreateAsync(
        Guid userId, CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        var today = clock.Today();
        var errors = OrderValidator.ValidateCreate(request, today);
        if (errors.Count > 0)
            return Error.Validation(errors);

        var client = await users.GetByIdAsync(userId, cancellationToken);
        if (client is not { Role: UserRole.Client })
            return OrderErrors.ClientsOnly;

        // Same rule as the search: an incomplete profile does not receive orders.
        var professional = await profiles.GetWithAgendaByIdAsync(request.ProfessionalId!.Value, today, cancellationToken);
        if (professional is not { IsComplete: true })
            return ProfessionalErrors.NotFound;

        var (date, period) = (request.Date!.Value, request.Period!.Value);
        if (!Order.IsFree(professional, date, period))
            return OrderErrors.PeriodNotFree;
        if (await orders.HasOpenOrderAsync(client.Id, professional.Id, date, period, cancellationToken))
            return OrderErrors.Duplicate;

        var order = Order.Create(client, professional, date, period, request.ServiceType!.Value, request.ServiceMode!.Value,
            request.GuestCount!.Value, request.Description!, today);
        orders.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OrderResponse.From(order, userId, today);
    }

    public async Task<Result<IReadOnlyList<OrderSummaryResponse>>> ListAsync(
        Guid userId, CancellationToken cancellationToken = default)
    {
        var today = clock.Today();
        var list = await orders.ListForUserAsync(userId, cancellationToken);
        return list.Select(o => OrderSummaryResponse.From(o, userId, today)).ToList();
    }

    public async Task<Result<OrderResponse>> GetAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await FindAsync(userId, orderId, cancellationToken);
        return order is null ? OrderErrors.NotFound : OrderResponse.From(order, userId, clock.Today());
    }

    public async Task<Result<IReadOnlyList<OrderMessageResponse>>> GetMessagesAsync(
        Guid userId, Guid orderId, CancellationToken cancellationToken = default)
    {
        if (await FindAsync(userId, orderId, cancellationToken) is null)
            return OrderErrors.NotFound;

        var messages = await orders.GetMessagesAsync(orderId, cancellationToken);
        return messages.Select(OrderMessageResponse.From).ToList();
    }

    public async Task<Result<OrderMessageResponse>> SendMessageAsync(
        Guid userId, Guid orderId, SendMessageRequest request, CancellationToken cancellationToken = default)
    {
        var errors = OrderValidator.ValidateMessage(request);
        if (errors.Count > 0)
            return Error.Validation(errors);

        var order = await FindAsync(userId, orderId, cancellationToken);
        if (order is null)
            return OrderErrors.NotFound;
        if (order.IsClosed)
            return OrderErrors.Closed;

        var message = order.AddMessage(userId, request.Text!);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OrderMessageResponse.From(message);
    }

    public async Task<Result<OrderResponse>> SendProposalAsync(
        Guid userId, Guid orderId, SendProposalRequest request, CancellationToken cancellationToken = default)
    {
        var errors = OrderValidator.ValidateProposal(request, feeRule);
        if (errors.Count > 0)
            return Error.Validation(errors);

        var today = clock.Today();
        return await ChangeAsync(userId, orderId, asClient: false, "enviar proposta", order =>
        {
            if (order.CanSendProposal(today))
                return order.ServiceMode == ServiceMode.CookOnly && (request.IngredientsCost ?? 0) != 0
                    ? Error.Validation(new Dictionary<string, string[]>
                    {
                        ["ingredientsCost"] = ["Em \"Só cozinha\" o cliente compra os ingredientes: deixe o custo em zero."],
                    })
                    : null;
            return order.Status == OrderStatus.ProposalSent
                ? OrderErrors.InvalidStatus("Já existe uma proposta esperando a resposta do cliente.")
                : OrderErrors.InvalidStatus("Esse pedido não está esperando proposta.");
        }, order =>
        {
            // Price = hours × hourly rate + ingredients. The fees and the rule used are worked out now and kept in the
            // proposal (README, "Taxa de serviço").
            var (hours, rate, ingredientsCost) = (request.Hours!.Value, request.HourlyRate!.Value, request.IngredientsCost ?? 0);
            var price = OrderProposal.PriceFor(hours, rate, ingredientsCost);
            order.SendProposal(hours, rate, request.Ingredients!, ingredientsCost, feeRule.Calculate(price), today);
        }, today, cancellationToken);
    }

    public Task<Result<OrderResponse>> AcceptProposalAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default)
    {
        var today = clock.Today();
        return ChangeAsync(userId, orderId, asClient: true, "aceitar a proposta",
            order => order.CanAnswerProposal(today) ? null : NoOpenProposal,
            order => order.AcceptProposal(today), today, cancellationToken);
    }

    public Task<Result<OrderResponse>> RejectProposalAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default)
    {
        var today = clock.Today();
        return ChangeAsync(userId, orderId, asClient: true, "recusar a proposta",
            order => order.CanAnswerProposal(today) ? null : NoOpenProposal,
            order => order.RejectProposal(), today, cancellationToken);
    }

    /// <summary>Reason given to the orders cancelled because someone else paid for the same period.</summary>
    public const string CompetitorPaidReason = "Outro cliente reservou esse período.";

    public async Task<Result<OrderResponse>> PayAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default)
    {
        var today = clock.Today();
        var order = await FindAsync(userId, orderId, cancellationToken);
        if (order is null)
            return OrderErrors.NotFound;
        if (order.ClientId != userId)
            return OrderErrors.ClientOnly("pagar o pedido");
        if (order.IsClosed)
            return OrderErrors.Closed;
        if (order.IsExpired(today))
            return OrderErrors.Expired;
        if (!order.CanPay(today))
            return order.Status is OrderStatus.Confirmed or OrderStatus.Delivered
                ? OrderErrors.InvalidStatus("Esse pedido já foi pago.")
                : OrderErrors.InvalidStatus("O pagamento libera depois que você aceita a proposta.");

        // The agenda may have changed since the order was made (the chef removed the period, or another order paid).
        var professional = await profiles.GetWithAgendaByIdAsync(order.ProfessionalProfileId, order.Date, cancellationToken);
        var day = professional?.FindAvailableDate(order.Date);
        if (day is null || !day.FreePeriods.HasFlag(order.Period))
            return OrderErrors.PeriodNotFree;

        order.ConfirmPayment(day, today);
        foreach (var other in await orders.ListCompetingOpenAsync(order, cancellationToken))
            other.Cancel(CompetitorPaidReason);

        try
        {
            // One save: the booking, this order and the cancelled ones go together, or nothing does.
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return OrderErrors.PeriodTaken; // another payment booked the period first (see AvailableDateConfiguration)
        }

        return OrderResponse.From(order, userId, today);
    }

    public Task<Result<OrderResponse>> MarkDeliveredAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default)
    {
        var today = clock.Today();
        return ChangeAsync(userId, orderId, asClient: false, "marcar como realizado",
            order => order.CanMarkDelivered(today) ? null
                : order.Status == OrderStatus.Confirmed
                    ? OrderErrors.InvalidStatus("Só dá pra marcar como realizado a partir do dia do pedido.")
                    : OrderErrors.InvalidStatus("Só pedidos pagos podem ser marcados como realizados."),
            order => order.MarkDelivered(today), today, cancellationToken, checkExpired: false);
    }

    public Task<Result<OrderResponse>> CompleteAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default)
    {
        var today = clock.Today();
        return ChangeAsync(userId, orderId, asClient: true, "confirmar que o serviço foi realizado",
            order => order.CanComplete ? null
                : OrderErrors.InvalidStatus("O profissional ainda não marcou o serviço como realizado."),
            order => order.Complete(), today, cancellationToken, checkExpired: false);
    }

    public async Task<Result<OrderResponse>> ReviewAsync(
        Guid userId, Guid orderId, ReviewRequest request, CancellationToken cancellationToken = default)
    {
        var errors = OrderValidator.ValidateReview(request);
        if (errors.Count > 0)
            return Error.Validation(errors);

        var today = clock.Today();
        var order = await FindAsync(userId, orderId, cancellationToken);
        if (order is null)
            return OrderErrors.NotFound;
        if (order.ClientId != userId)
            return OrderErrors.ClientOnly("avaliar o pedido");
        if (!order.CanReview)
            return order.Review is not null
                ? OrderErrors.InvalidStatus("Esse pedido já foi avaliado.")
                : OrderErrors.InvalidStatus("A avaliação libera depois que você confirma que o serviço foi realizado.");

        order.AddReview(request.Rating!.Value, request.Comment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OrderResponse.From(order, userId, today);
    }

    public Task<Result<OrderResponse>> DeclineAsync(
        Guid userId, Guid orderId, CloseOrderRequest? request, CancellationToken cancellationToken = default)
    {
        var errors = OrderValidator.ValidateClose(request);
        if (errors.Count > 0)
            return Task.FromResult<Result<OrderResponse>>(Error.Validation(errors));

        var today = clock.Today();
        return ChangeAsync(userId, orderId, asClient: false, "recusar o pedido",
            order => order.CanDecline ? null
                : order.IsClosed ? OrderErrors.Closed
                : OrderErrors.InvalidStatus("Depois que o cliente aceita a proposta, o pedido não pode mais ser recusado."),
            order => order.Decline(request?.Reason), today, cancellationToken, checkExpired: false);
    }

    public Task<Result<OrderResponse>> CancelAsync(
        Guid userId, Guid orderId, CloseOrderRequest? request, CancellationToken cancellationToken = default)
    {
        var errors = OrderValidator.ValidateClose(request);
        if (errors.Count > 0)
            return Task.FromResult<Result<OrderResponse>>(Error.Validation(errors));

        var today = clock.Today();
        return ChangeAsync(userId, orderId, asClient: true, "cancelar o pedido",
            order => order.CanCancel ? null
                : order.IsClosed ? OrderErrors.Closed
                : OrderErrors.InvalidStatus("Depois do pagamento, o pedido não pode mais ser cancelado."),
            order => order.Cancel(request?.Reason), today, cancellationToken, checkExpired: false);
    }

    public ServiceFeeResponse GetServiceFee(UserRole role) => role == UserRole.Client
        ? new(role, feeRule.ClientPercent, feeRule.ClientMinimum)
        : new(role, feeRule.ProfessionalPercent, feeRule.ProfessionalMinimum);

    private static readonly Error NoOpenProposal = OrderErrors.InvalidStatus("Não há proposta em aberto pra responder.");

    /// <summary>Order of this user (as client or professional), or null: other people's orders look missing.</summary>
    private async Task<Order?> FindAsync(Guid userId, Guid orderId, CancellationToken cancellationToken)
    {
        var order = await orders.GetAsync(orderId, cancellationToken);
        return order is not null && order.IsParticipant(userId) ? order : null;
    }

    /// <summary>
    /// The common path of every action: find the order, check the side (client or professional), the date and the
    /// status, then change it and save. Cancelling and declining are allowed after the date (to clean up the list).
    /// </summary>
    private async Task<Result<OrderResponse>> ChangeAsync(
        Guid userId, Guid orderId, bool asClient, string action, Func<Order, Error?> check, Action<Order> change,
        DateOnly today, CancellationToken cancellationToken, bool checkExpired = true)
    {
        var order = await FindAsync(userId, orderId, cancellationToken);
        if (order is null)
            return OrderErrors.NotFound;

        var isClient = order.ClientId == userId;
        if (asClient && !isClient)
            return OrderErrors.ClientOnly(action);
        if (!asClient && isClient)
            return OrderErrors.ProfessionalOnly(action);
        if (order.IsClosed)
            return OrderErrors.Closed;
        if (checkExpired && order.IsExpired(today))
            return OrderErrors.Expired;
        if (check(order) is { } error)
            return error;

        change(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OrderResponse.From(order, userId, today);
    }
}
