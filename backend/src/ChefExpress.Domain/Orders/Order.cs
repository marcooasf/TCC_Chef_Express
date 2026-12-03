using ChefExpress.Domain.Common;
using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;

namespace ChefExpress.Domain.Orders;

/// <summary>
/// A client's request to a professional for a free day and period (story 5), with its conversation and proposals.
/// Every status change goes through a method that checks the flow of docs/tarefa-12/passo-1-status-e-tabelas.md.
/// The methods throw when the change is not allowed: services check first with the <c>Can...</c> members
/// and answer with a Portuguese error.
/// </summary>
public sealed class Order : Entity
{
    public const int DescriptionMaxLength = 2000;
    public const int MaxGuests = 500;
    public const int CloseReasonMaxLength = 500;

    public Guid ClientId { get; private set; }
    public User Client { get; private set; } = null!;
    public Guid ProfessionalProfileId { get; private set; }
    public ProfessionalProfile Professional { get; private set; } = null!;

    public DateOnly Date { get; private set; }
    /// <summary>A single period (Morning, Afternoon or Evening).</summary>
    public DayPeriods Period { get; private set; }
    public ServiceType ServiceType { get; private set; }
    public ServiceMode ServiceMode { get; private set; }
    public int GuestCount { get; private set; }
    public string Description { get; private set; } = null!;

    public OrderStatus Status { get; private set; }
    /// <summary>Why it was declined or cancelled (optional).</summary>
    public string? CloseReason { get; private set; }
    /// <summary>When the simulated payment was confirmed (task 15); null while not paid.</summary>
    public DateTime? PaidAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    /// <summary>Last change (status or new message).</summary>
    public DateTime UpdatedAt { get; private set; }

    public ICollection<OrderMessage> Messages { get; private set; } = [];
    public ICollection<OrderProposal> Proposals { get; private set; } = [];
    /// <summary>The client's review, once the order is completed and reviewed (task 16).</summary>
    public OrderReview? Review { get; private set; }

    private Order() { } // EF Core

    /// <summary>
    /// A client asks a professional for a free day and period (story 5).
    /// The professional's agenda must be loaded: the day has to be free (not booked) in that period.
    /// <paramref name="today"/> is Brasília's date, given by the caller.
    /// </summary>
    public static Order Create(
        User client, ProfessionalProfile professional, DateOnly date, DayPeriods period,
        ServiceType serviceType, ServiceMode serviceMode, int guestCount, string description, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(professional);
        if (client.Role != UserRole.Client)
            throw new ArgumentException("Only clients can place orders.", nameof(client));
        if (date < today)
            throw new ArgumentOutOfRangeException(nameof(date), date, "The date has passed.");
        if (period is not (DayPeriods.Morning or DayPeriods.Afternoon or DayPeriods.Evening))
            throw new ArgumentException("Choose a single period.", nameof(period));
        if (!Enum.IsDefined(serviceType))
            throw new ArgumentOutOfRangeException(nameof(serviceType), serviceType, "Unknown service type.");
        if (!Enum.IsDefined(serviceMode))
            throw new ArgumentOutOfRangeException(nameof(serviceMode), serviceMode, "Unknown service mode.");
        if (guestCount is < 1 or > MaxGuests)
            throw new ArgumentOutOfRangeException(nameof(guestCount), guestCount, $"Between 1 and {MaxGuests} guests.");
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        description = description.Trim();
        if (description.Length > DescriptionMaxLength)
            throw new ArgumentException($"At most {DescriptionMaxLength} characters.", nameof(description));

        if (!IsFree(professional, date, period))
            throw new InvalidOperationException($"The professional is not free on {date} ({period}).");

        var now = DateTime.UtcNow;
        return new Order
        {
            ClientId = client.Id,
            Client = client,
            ProfessionalProfileId = professional.Id,
            Professional = professional,
            Date = date,
            Period = period,
            ServiceType = serviceType,
            ServiceMode = serviceMode,
            GuestCount = guestCount,
            Description = description,
            Status = OrderStatus.AwaitingProposal,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    /// <summary>The day is in the professional's agenda and that period is offered and not booked.</summary>
    public static bool IsFree(ProfessionalProfile professional, DateOnly date, DayPeriods period) =>
        professional.FindAvailableDate(date) is { } day && day.FreePeriods.HasFlag(period);

    /// <summary>The proposal waiting for the client, if any.</summary>
    public OrderProposal? CurrentProposal => Proposals.FirstOrDefault(p => p.Status == ProposalStatus.Pending);

    /// <summary>Open statuses whose date has passed: nothing can move forward any more (decision 2 of step 1).</summary>
    public bool IsExpired(DateOnly today) =>
        Date < today && Status is OrderStatus.AwaitingProposal or OrderStatus.ProposalSent or OrderStatus.AwaitingPayment;

    public bool IsClosed => Status is OrderStatus.Completed or OrderStatus.Declined or OrderStatus.Cancelled;

    public bool CanSendProposal(DateOnly today) => Status == OrderStatus.AwaitingProposal && !IsExpired(today);

    public bool CanAnswerProposal(DateOnly today) => Status == OrderStatus.ProposalSent && !IsExpired(today);

    public bool CanPay(DateOnly today) => Status == OrderStatus.AwaitingPayment && !IsExpired(today);

    public bool CanMarkDelivered(DateOnly today) => Status == OrderStatus.Confirmed && today >= Date;

    public bool CanComplete => Status == OrderStatus.Delivered;

    /// <summary>Task 16: the client reviews a completed order, once.</summary>
    public bool CanReview => Status == OrderStatus.Completed && Review is null;

    public bool CanDecline => Status is OrderStatus.AwaitingProposal or OrderStatus.ProposalSent;

    public bool CanCancel => Status is OrderStatus.AwaitingProposal or OrderStatus.ProposalSent or OrderStatus.AwaitingPayment;

    /// <summary>True for the client and for the professional's user (the professional must be loaded).</summary>
    public bool IsParticipant(Guid userId) => userId == ClientId || userId == Professional.UserId;

    /// <summary>Task 13: the professional sends a proposal.</summary>
    /// <remarks>
    /// The price is hours × hourly rate + ingredients cost (<see cref="OrderProposal.PriceFor"/>); the fees must have been
    /// worked out on that price. With <see cref="ServiceMode.CookOnly"/> the client buys the ingredients, so their cost is 0.
    /// </remarks>
    public OrderProposal SendProposal(
        decimal hours, decimal hourlyRate, string ingredients, decimal ingredientsCost, ProposalFees fees, DateOnly today)
    {
        EnsureCan(CanSendProposal(today), "send a proposal");
        if (ServiceMode == ServiceMode.CookOnly && ingredientsCost != 0)
            throw new ArgumentException("With CookOnly the client provides the ingredients.", nameof(ingredientsCost));
        var proposal = new OrderProposal(Id, hours, hourlyRate, ingredients, ingredientsCost, fees);
        Proposals.Add(proposal);
        SetStatus(OrderStatus.ProposalSent);
        return proposal;
    }

    /// <summary>Task 13: the client accepts the pending proposal.</summary>
    public void AcceptProposal(DateOnly today)
    {
        EnsureCan(CanAnswerProposal(today), "accept the proposal");
        CurrentProposal!.Accept();
        SetStatus(OrderStatus.AwaitingPayment);
    }

    /// <summary>Task 13: the client rejects the pending proposal; the professional may send another one.</summary>
    public void RejectProposal()
    {
        EnsureCan(Status == OrderStatus.ProposalSent, "reject the proposal");
        CurrentProposal!.Reject();
        SetStatus(OrderStatus.AwaitingProposal);
    }

    /// <summary>Task 15: the simulated payment. Books the order's period (not the whole day) in the professional's agenda.</summary>
    public void ConfirmPayment(AvailableDate day, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(day);
        EnsureCan(CanPay(today), "confirm the payment");
        if (day.ProfessionalProfileId != ProfessionalProfileId || day.Date != Date)
            throw new ArgumentException("This is not the day of the order.", nameof(day));
        day.Book(Period);
        PaidAt = DateTime.UtcNow;
        SetStatus(OrderStatus.Confirmed);
    }

    /// <summary>
    /// Same professional, day and period: only one of them can be paid. Task 15 cancels the open orders that
    /// compete with the one just paid.
    /// </summary>
    public bool CompetesWith(Order other) =>
        other.Id != Id && other.ProfessionalProfileId == ProfessionalProfileId && other.Date == Date && other.Period == Period;

    /// <summary>Task 16: the professional says the service was done (from the order's day on).</summary>
    public void MarkDelivered(DateOnly today)
    {
        EnsureCan(CanMarkDelivered(today), "mark it as delivered");
        SetStatus(OrderStatus.Delivered);
    }

    /// <summary>Task 16: the client confirms the service was done.</summary>
    public void Complete()
    {
        EnsureCan(CanComplete, "complete it");
        SetStatus(OrderStatus.Completed);
    }

    /// <summary>Task 16: the client rates the completed order (1 to 5) with an optional comment.</summary>
    public OrderReview AddReview(int rating, string? comment)
    {
        EnsureCan(CanReview, "review it");
        Review = new OrderReview(Id, ProfessionalProfileId, rating, comment);
        Touch();
        return Review;
    }

    /// <summary>Task 13: the professional declines, with or without a proposal sent before.</summary>
    public void Decline(string? reason)
    {
        EnsureCan(CanDecline, "decline it");
        Close(OrderStatus.Declined, reason);
    }

    /// <summary>
    /// Task 13: the client gives up before paying. Task 15: automatic when another client paid for the same day
    /// (the service gives the reason, e.g. "Outro cliente reservou esse dia.").
    /// </summary>
    public void Cancel(string? reason)
    {
        EnsureCan(CanCancel, "cancel it");
        Close(OrderStatus.Cancelled, reason);
    }

    /// <summary>Only the client and the professional of the order write, and only while it is open (story 6).</summary>
    public OrderMessage AddMessage(Guid authorId, string text)
    {
        if (!IsParticipant(authorId))
            throw new InvalidOperationException("Only the client and the professional of the order can write.");
        if (IsClosed)
            throw new InvalidOperationException("The order is closed.");

        var message = new OrderMessage(Id, authorId, text);
        Messages.Add(message);
        Touch();
        return message;
    }

    private void Close(OrderStatus status, string? reason)
    {
        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (reason is { Length: > CloseReasonMaxLength })
            throw new ArgumentException($"At most {CloseReasonMaxLength} characters.", nameof(reason));

        CurrentProposal?.Close();
        CloseReason = reason;
        SetStatus(status);
    }

    private void EnsureCan(bool allowed, string action)
    {
        if (!allowed)
            throw new InvalidOperationException($"Cannot {action}: the order is {Status} for {Date}.");
    }

    private void SetStatus(OrderStatus status)
    {
        Status = status;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
