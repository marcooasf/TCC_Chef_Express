using ChefExpress.Domain.Orders;
using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;

namespace ChefExpress.UnitTests.Domain;

public sealed class OrderTests
{
    private static readonly DateOnly Today = new(2026, 12, 3);
    private static readonly DateOnly Day = Today.AddDays(7);
    private static readonly ProposalFees Fees = new(10m, 7.5m, 0.05m, 10m, 0.05m, 5m);

    private readonly User _client = User.Create("Carla", "carla@example.com", "hash", UserRole.Client);
    private readonly User _chef = User.Create("Ana", "ana@example.com", "hash", UserRole.Professional);

    public OrderTests()
    {
        Chef.SetAvailableDate(Day, DayPeriods.Afternoon | DayPeriods.Evening);
    }

    private ProfessionalProfile Chef => _chef.ProfessionalProfile!;

    private Order NewOrder(DateOnly? date = null, DayPeriods period = DayPeriods.Evening, int guests = 20) =>
        Order.Create(_client, Chef, date ?? Day, period, ServiceType.Event, ServiceMode.FullService,
            guests, "  Jantar de aniversário  ", Today);

    private static void Propose(Order order, decimal price = 150m) =>
        order.SendProposal(4m, price / 4m, "Carnes, acompanhamentos e utensílios.", 0m, Fees, Today);

    [Fact]
    public void Create_starts_awaiting_proposal()
    {
        var order = NewOrder();

        Assert.Equal(OrderStatus.AwaitingProposal, order.Status);
        Assert.Equal((_client.Id, Chef.Id, Day, DayPeriods.Evening), (order.ClientId, order.ProfessionalProfileId, order.Date, order.Period));
        Assert.Equal((ServiceType.Event, ServiceMode.FullService, 20), (order.ServiceType, order.ServiceMode, order.GuestCount));
        Assert.Equal("Jantar de aniversário", order.Description);
        Assert.Null(order.CurrentProposal);
    }

    [Fact]
    public void Create_requires_a_free_day_and_period()
    {
        // Not in the agenda; free only in the afternoon and evening; booked.
        Assert.Throws<InvalidOperationException>(() => NewOrder(date: Day.AddDays(1)));
        Assert.Throws<InvalidOperationException>(() => NewOrder(period: DayPeriods.Morning));

        // Booking is by period: the booked evening is taken, the afternoon of the same day is still free.
        Chef.FindAvailableDate(Day)!.Book(DayPeriods.Evening);
        Assert.Throws<InvalidOperationException>(() => NewOrder());
        Assert.Equal(DayPeriods.Afternoon, NewOrder(period: DayPeriods.Afternoon).Period);
    }

    [Fact]
    public void Create_rejects_past_date_several_periods_and_bad_guest_count()
    {
        Chef.SetAvailableDate(Today.AddDays(-1), DayPeriods.All);

        Assert.Throws<ArgumentOutOfRangeException>(() => NewOrder(date: Today.AddDays(-1)));
        Assert.Throws<ArgumentException>(() => NewOrder(period: DayPeriods.Afternoon | DayPeriods.Evening));
        Assert.Throws<ArgumentOutOfRangeException>(() => NewOrder(guests: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => NewOrder(guests: Order.MaxGuests + 1));
    }

    [Fact]
    public void Only_clients_place_orders()
    {
        var otherChef = User.Create("Bruno", "bruno@example.com", "hash", UserRole.Professional);

        Assert.Throws<ArgumentException>(() => Order.Create(otherChef, Chef, Day, DayPeriods.Evening,
            ServiceType.Event, ServiceMode.CookOnly, 10, "Festa", Today));
    }

    [Fact]
    public void Full_flow_reaches_completed()
    {
        var order = NewOrder();

        Propose(order);
        Assert.Equal(OrderStatus.ProposalSent, order.Status);
        Assert.Equal(160m, order.CurrentProposal!.ClientTotal);
        Assert.Equal(142.5m, order.CurrentProposal.ProfessionalNet);

        order.AcceptProposal(Today);
        Assert.Equal(OrderStatus.AwaitingPayment, order.Status);
        Assert.Equal(ProposalStatus.Accepted, Assert.Single(order.Proposals).Status);

        order.ConfirmPayment(Chef.FindAvailableDate(Day)!, Today);
        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.Equal(DayPeriods.Evening, Chef.FindAvailableDate(Day)!.BookedPeriods);   // only the order's period
        Assert.Equal(DayPeriods.Afternoon, Chef.FindAvailableDate(Day)!.FreePeriods);

        order.MarkDelivered(Day);
        Assert.Equal(OrderStatus.Delivered, order.Status);

        order.Complete();
        Assert.Equal(OrderStatus.Completed, order.Status);
        Assert.True(order.IsClosed);
    }

    [Fact]
    public void Rejected_proposal_goes_back_and_a_new_one_can_be_sent()
    {
        var order = NewOrder();
        Propose(order, 300m);

        order.RejectProposal();
        Assert.Equal(OrderStatus.AwaitingProposal, order.Status);

        Propose(order, 250m);
        Assert.Equal(OrderStatus.ProposalSent, order.Status);
        Assert.Equal(
            [(300m, ProposalStatus.Rejected), (250m, ProposalStatus.Pending)],
            order.Proposals.Select(p => (p.ServicePrice, p.Status)));
    }

    [Fact]
    public void Decline_and_cancel_close_the_open_proposal()
    {
        var declined = NewOrder();
        Propose(declined);
        declined.Decline("  Não atendo festas desse tamanho.  ");

        var cancelled = NewOrder();
        Propose(cancelled);
        cancelled.Cancel("   ");

        Assert.Equal((OrderStatus.Declined, "Não atendo festas desse tamanho."), (declined.Status, declined.CloseReason));
        Assert.Equal((OrderStatus.Cancelled, (string?)null), (cancelled.Status, cancelled.CloseReason));
        Assert.All(declined.Proposals.Concat(cancelled.Proposals), p => Assert.Equal(ProposalStatus.Closed, p.Status));
    }

    [Fact]
    public void Wrong_status_is_refused()
    {
        var order = NewOrder();
        Assert.Throws<InvalidOperationException>(() => order.AcceptProposal(Today));     // no proposal
        Assert.Throws<InvalidOperationException>(() => order.Complete());                 // not delivered

        Propose(order);
        Assert.Throws<InvalidOperationException>(() => Propose(order));                   // one pending at a time
        Assert.Throws<InvalidOperationException>(() =>
            order.ConfirmPayment(Chef.FindAvailableDate(Day)!, Today));                   // not accepted

        order.AcceptProposal(Today);
        Assert.Throws<InvalidOperationException>(() => order.Decline(null));              // chef declines only before accepting
        order.ConfirmPayment(Chef.FindAvailableDate(Day)!, Today);
        Assert.Throws<InvalidOperationException>(() => order.Cancel(null));               // no cancelling after paying (MVP)
    }

    [Fact]
    public void Expired_order_cannot_move_forward()
    {
        var order = NewOrder();
        Propose(order);
        var afterTheDay = Day.AddDays(1);

        Assert.True(order.IsExpired(afterTheDay));
        Assert.False(order.CanAnswerProposal(afterTheDay));
        Assert.Throws<InvalidOperationException>(() => order.AcceptProposal(afterTheDay));

        order.Cancel(null); // cleaning up is still allowed
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.False(order.IsExpired(afterTheDay)); // closed orders are not "expired"
    }

    [Fact]
    public void Cannot_mark_delivered_before_the_day()
    {
        var order = NewOrder();
        Propose(order);
        order.AcceptProposal(Today);
        order.ConfirmPayment(Chef.FindAvailableDate(Day)!, Today);

        Assert.False(order.CanMarkDelivered(Day.AddDays(-1)));
        Assert.Throws<InvalidOperationException>(() => order.MarkDelivered(Day.AddDays(-1)));
        Assert.True(order.CanMarkDelivered(Day));
    }

    [Fact]
    public void Pay_books_the_day_and_refuses_a_day_already_booked()
    {
        var first = NewOrder();
        var second = NewOrder();
        foreach (var order in new[] { first, second })
        {
            Propose(order);
            order.AcceptProposal(Today);
        }

        first.ConfirmPayment(Chef.FindAvailableDate(Day)!, Today);

        Assert.Throws<InvalidOperationException>(() => second.ConfirmPayment(Chef.FindAvailableDate(Day)!, Today));
        Assert.Equal(OrderStatus.AwaitingPayment, second.Status);
    }

    [Fact]
    public void Orders_for_different_periods_of_the_same_day_can_both_be_paid()
    {
        var dinner = NewOrder(period: DayPeriods.Evening);
        var lunch = NewOrder(period: DayPeriods.Afternoon);
        foreach (var order in new[] { dinner, lunch })
        {
            Propose(order);
            order.AcceptProposal(Today);
        }

        dinner.ConfirmPayment(Chef.FindAvailableDate(Day)!, Today);
        lunch.ConfirmPayment(Chef.FindAvailableDate(Day)!, Today);

        Assert.Equal((OrderStatus.Confirmed, OrderStatus.Confirmed), (dinner.Status, lunch.Status));
        Assert.True(Chef.FindAvailableDate(Day)!.IsFullyBooked);
    }

    [Fact]
    public void Only_orders_for_the_same_day_and_period_compete()
    {
        var order = NewOrder(period: DayPeriods.Evening);

        Assert.True(order.CompetesWith(NewOrder(period: DayPeriods.Evening)));
        Assert.False(order.CompetesWith(NewOrder(period: DayPeriods.Afternoon)));
        Assert.False(order.CompetesWith(order));
    }

    [Fact]
    public void Only_participants_write_while_open()
    {
        var order = NewOrder();

        order.AddMessage(_client.Id, "  Olá, tudo bem?  ");
        order.AddMessage(_chef.Id, "Tudo! Quantos convidados?");

        Assert.Equal(["Olá, tudo bem?", "Tudo! Quantos convidados?"], order.Messages.Select(m => m.Text));
        Assert.Throws<InvalidOperationException>(() => order.AddMessage(Guid.NewGuid(), "Oi"));
        Assert.Throws<ArgumentException>(() => order.AddMessage(_client.Id, "   "));

        order.Decline(null);
        Assert.Throws<InvalidOperationException>(() => order.AddMessage(_client.Id, "E agora?"));
    }

    [Theory]
    [InlineData(0, 150)]
    [InlineData(4.3, 150)]
    [InlineData(25, 150)]
    [InlineData(4, 0)]
    public void Proposal_values_are_checked(decimal hours, decimal hourlyRate)
    {
        var order = NewOrder();

        Assert.Throws<ArgumentOutOfRangeException>(() => order.SendProposal(hours, hourlyRate, "Ingredientes", 0m, Fees, Today));
        Assert.Throws<ArgumentOutOfRangeException>(() => order.SendProposal(4m, 150m, "Ingredientes", -1m, Fees, Today));
        Assert.Throws<ArgumentException>(() => order.SendProposal(4m, 150m, "  ", 0m, Fees, Today));
        Assert.Equal(OrderStatus.AwaitingProposal, order.Status);
    }

    [Fact]
    public void Proposal_price_is_worked_out_and_cook_only_has_no_ingredients_cost()
    {
        var order = NewOrder();
        var cookOnly = Order.Create(_client, Chef, Day, DayPeriods.Afternoon, ServiceType.Event, ServiceMode.CookOnly,
            10, "Festa", Today);

        var proposal = order.SendProposal(4.5m, 180m, "Carnes", 120m, Fees, Today);

        Assert.Equal(930m, proposal.ServicePrice);   // 4,5 h × 180 + 120
        Assert.Equal(930m, OrderProposal.PriceFor(4.5m, 180m, 120m));
        Assert.Throws<ArgumentException>(() => cookOnly.SendProposal(4m, 150m, "Só cozinha", 50m, Fees, Today));
    }
}
