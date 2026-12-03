using ChefExpress.Domain.Orders;
using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;

namespace ChefExpress.Application.Orders;

/// <summary>Body of <c>POST /api/orders</c>. Fields are nullable only so the validator answers in Portuguese.</summary>
public sealed record CreateOrderRequest(
    Guid? ProfessionalId,
    DateOnly? Date,
    DayPeriods? Period,
    ServiceType? ServiceType,
    ServiceMode? ServiceMode,
    int? GuestCount,
    string? Description);

/// <summary>Body of <c>POST /api/orders/{id}/proposals</c>.</summary>
/// <summary>
/// Body of <c>POST /api/orders/{id}/proposals</c>. The service price is worked out: hours × hourly rate + ingredients
/// cost. The ingredients cost is optional (0) and only allowed when the professional brings them ("Leva tudo").
/// </summary>
public sealed record SendProposalRequest(decimal? Hours, string? Ingredients, decimal? HourlyRate, decimal? IngredientsCost);

/// <summary>Body of <c>POST /api/orders/{id}/messages</c>.</summary>
public sealed record SendMessageRequest(string? Text);

/// <summary>Body of <c>POST /api/orders/{id}/review</c> (task 16): rating 1 to 5 and an optional comment.</summary>
public sealed record ReviewRequest(int? Rating, string? Comment);

public sealed record ReviewResponse(int Rating, string? Comment, DateTime CreatedAt)
{
    public static ReviewResponse From(OrderReview review) => new(review.Rating, review.Comment, review.CreatedAt);
}

/// <summary>Body of <c>decline</c> and <c>cancel</c>: an optional reason.</summary>
public sealed record CloseOrderRequest(string? Reason);

/// <summary>What the logged-in user can do on the order right now (the screen shows only these buttons).</summary>
public enum OrderAction
{
    SendMessage,
    SendProposal,
    Decline,
    AcceptProposal,
    RejectProposal,
    Cancel,
    /// <summary>Task 15 (simulated payment).</summary>
    Pay,
    /// <summary>Task 16.</summary>
    MarkDelivered,
    /// <summary>Task 16.</summary>
    Complete,
    /// <summary>Task 16: the client rates the completed order.</summary>
    Review,
}

public sealed record OrderClientResponse(Guid Id, string Name);

/// <param name="Id">Profile id (the one of the public profile).</param>
/// <param name="HourlyRate">The profile's current hourly rate (the proposal form starts from it).</param>
public sealed record OrderProfessionalResponse(Guid Id, Guid UserId, string Name, string? PhotoUrl, decimal HourlyRate);

/// <summary>
/// A proposal as the viewer sees it: each side sees only their own fee (the client: fee and total;
/// the professional: fee and what they receive). The other side's numbers are null.
/// </summary>
public sealed record ProposalResponse(
    Guid Id,
    decimal Hours,
    decimal HourlyRate,
    string Ingredients,
    decimal IngredientsCost,
    decimal ServicePrice,
    decimal? ClientFee,
    decimal? ClientTotal,
    decimal? ProfessionalFee,
    decimal? ProfessionalNet,
    ProposalStatus Status,
    DateTime SentAt,
    DateTime? RespondedAt)
{
    public static ProposalResponse From(OrderProposal p, bool forClient) => new(
        p.Id, p.Hours, p.HourlyRate, p.Ingredients, p.IngredientsCost, p.ServicePrice,
        forClient ? p.ClientFee : null,
        forClient ? p.ClientTotal : null,
        forClient ? null : p.ProfessionalFee,
        forClient ? null : p.ProfessionalNet,
        p.Status, p.SentAt, p.RespondedAt);
}

/// <summary>An order opened by its client or its professional.</summary>
/// <param name="ViewerRole">The logged-in user's side in this order.</param>
/// <param name="Proposals">Oldest first; the last one is the current (or accepted) one.</param>
public sealed record OrderResponse(
    Guid Id,
    OrderStatus Status,
    bool IsExpired,
    DateOnly Date,
    DayPeriods Period,
    ServiceType ServiceType,
    ServiceMode ServiceMode,
    int GuestCount,
    string Description,
    string? CloseReason,
    UserRole ViewerRole,
    OrderClientResponse Client,
    OrderProfessionalResponse Professional,
    IReadOnlyList<ProposalResponse> Proposals,
    IReadOnlyList<OrderAction> Actions,
    DateTime? PaidAt,
    ReviewResponse? Review,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public static OrderResponse From(Order order, Guid viewerId, DateOnly today)
    {
        var forClient = viewerId == order.ClientId;
        return new(
            order.Id, order.Status, order.IsExpired(today), order.Date, order.Period, order.ServiceType, order.ServiceMode,
            order.GuestCount, order.Description, order.CloseReason,
            forClient ? UserRole.Client : UserRole.Professional,
            new OrderClientResponse(order.ClientId, order.Client.Name),
            new OrderProfessionalResponse(order.ProfessionalProfileId, order.Professional.UserId,
                order.Professional.User.Name, order.Professional.PhotoUrl,
                order.Professional.BasePrice),
            [.. order.Proposals.OrderBy(p => p.SentAt).Select(p => ProposalResponse.From(p, forClient))],
            ActionsFor(order, forClient, today),
            order.PaidAt, order.Review is { } review ? ReviewResponse.From(review) : null,
            order.CreatedAt, order.UpdatedAt);
    }

    /// <summary>The order's rules (the Can... members) applied to the viewer's side.</summary>
    public static IReadOnlyList<OrderAction> ActionsFor(Order order, bool forClient, DateOnly today)
    {
        var actions = new List<OrderAction>();
        if (!order.IsClosed)
            actions.Add(OrderAction.SendMessage);

        if (forClient)
        {
            if (order.CanAnswerProposal(today))
                actions.AddRange([OrderAction.AcceptProposal, OrderAction.RejectProposal]);
            if (order.CanPay(today))
                actions.Add(OrderAction.Pay);
            if (order.CanComplete)
                actions.Add(OrderAction.Complete);
            if (order.CanReview)
                actions.Add(OrderAction.Review);
            if (order.CanCancel)
                actions.Add(OrderAction.Cancel);
        }
        else
        {
            if (order.CanSendProposal(today))
                actions.Add(OrderAction.SendProposal);
            if (order.CanMarkDelivered(today))
                actions.Add(OrderAction.MarkDelivered);
            if (order.CanDecline)
                actions.Add(OrderAction.Decline);
        }

        return actions;
    }
}

/// <summary>A line of "Meus pedidos": the other person, the day and the status.</summary>
public sealed record OrderSummaryResponse(
    Guid Id,
    OrderStatus Status,
    bool IsExpired,
    DateOnly Date,
    DayPeriods Period,
    ServiceType ServiceType,
    int GuestCount,
    UserRole ViewerRole,
    string CounterpartName,
    string? CounterpartPhotoUrl,
    DateTime UpdatedAt)
{
    public static OrderSummaryResponse From(Order order, Guid viewerId, DateOnly today)
    {
        var forClient = viewerId == order.ClientId;
        return new(
            order.Id, order.Status, order.IsExpired(today), order.Date, order.Period, order.ServiceType, order.GuestCount,
            forClient ? UserRole.Client : UserRole.Professional,
            forClient ? order.Professional.User.Name : order.Client.Name,
            forClient ? order.Professional.PhotoUrl : null,
            order.UpdatedAt);
    }
}

public sealed record OrderMessageResponse(Guid Id, Guid AuthorId, string Text, DateTime SentAt)
{
    public static OrderMessageResponse From(OrderMessage m) => new(m.Id, m.AuthorId, m.Text, m.SentAt);
}

/// <summary>The fee of the caller's side, for the preview while a proposal is typed.</summary>
public sealed record ServiceFeeResponse(UserRole Side, decimal Percent, decimal Minimum);
