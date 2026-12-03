using ChefExpress.Application.Abstractions.Persistence;
using ChefExpress.Application.Common;
using ChefExpress.Application.Orders;
using ChefExpress.Application.Professionals;
using ChefExpress.Domain.Orders;
using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;

namespace ChefExpress.UnitTests.Application;

public sealed class OrderServiceTests
{
    // Noon of 2026-12-03 in Brasília (15:00 UTC).
    private static readonly DateOnly Today = new(2026, 12, 3);
    private static readonly DateOnly Day = Today.AddDays(7);
    private static readonly FixedClock Clock = new(new DateTimeOffset(2026, 12, 3, 15, 0, 0, TimeSpan.Zero));
    private static readonly ServiceFeeRule Fees = new(0.05m, 10m, 0.05m, 5m);

    private readonly User _client = User.Create("Carla", "carla@example.com", "hash", UserRole.Client);
    private readonly User _other = User.Create("Diego", "diego@example.com", "hash", UserRole.Client);
    private readonly User _chefUser = User.Create("Ana", "ana@example.com", "hash", UserRole.Professional);
    private readonly FakeOrders _orders = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly OrderService _service;

    public OrderServiceTests()
    {
        Chef.UpdateAddress("Blumenau", "SC", null);
        Chef.UpdateDetails("Churrasco", 150m);
        Chef.SetSkills([new Skill(2, "Churrasco")]);
        Chef.SetAvailableDate(Day, DayPeriods.Afternoon | DayPeriods.Evening);

        _service = new OrderService(_orders, new FakeUsers([_client, _other, _chefUser]), new FakeProfiles(Chef),
            _unitOfWork, Fees, Clock);
    }

    private ProfessionalProfile Chef => _chefUser.ProfessionalProfile!;

    private CreateOrderRequest Request(DayPeriods? period = DayPeriods.Evening, DateOnly? date = null) =>
        new(Chef.Id, date ?? Day, period, ServiceType.Event, ServiceMode.FullService, 20, "  Jantar de aniversário  ");

    private async Task<Guid> PlaceOrder(User? client = null) =>
        (await _service.CreateAsync((client ?? _client).Id, Request())).Value.Id;

    private Task<Result<OrderResponse>> Propose(Guid orderId, decimal price = 400m) =>
        _service.SendProposalAsync(_chefUser.Id, orderId, new SendProposalRequest(4m, "Carnes e utensílios", price / 4m, null));

    [Fact]
    public async Task Client_places_an_order_and_both_see_it()
    {
        var created = await _service.CreateAsync(_client.Id, Request());

        Assert.True(created.IsSuccess);
        Assert.Equal((OrderStatus.AwaitingProposal, "Jantar de aniversário", UserRole.Client),
            (created.Value.Status, created.Value.Description, created.Value.ViewerRole));
        Assert.Equal(("Ana", Chef.Id), (created.Value.Professional.Name, created.Value.Professional.Id));
        Assert.Equal(1, _unitOfWork.SaveCount);

        var clientList = (await _service.ListAsync(_client.Id)).Value;
        var chefList = (await _service.ListAsync(_chefUser.Id)).Value;
        Assert.Equal("Ana", Assert.Single(clientList).CounterpartName);
        Assert.Equal(("Carla", UserRole.Professional), (Assert.Single(chefList).CounterpartName, chefList[0].ViewerRole));
        Assert.Empty((await _service.ListAsync(_other.Id)).Value);
    }

    [Fact]
    public async Task Invalid_order_form_lists_every_problem_in_portuguese()
    {
        var result = await _service.CreateAsync(_client.Id,
            new CreateOrderRequest(null, Today.AddDays(-1), DayPeriods.Morning | DayPeriods.Evening, null, null, 0, " "));

        Assert.Equal(
            ["date", "description", "guestCount", "period", "professionalId", "serviceMode", "serviceType"],
            result.Error!.Details!.Keys.Order());
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Busy_period_and_a_second_open_order_are_refused()
    {
        Assert.Equal(OrderErrors.PeriodNotFree, (await _service.CreateAsync(_client.Id, Request(DayPeriods.Morning))).Error);

        await PlaceOrder();
        Assert.Equal(OrderErrors.Duplicate, (await _service.CreateAsync(_client.Id, Request())).Error);

        // Another client can still ask for the same day and period: whoever pays first takes it (task 15).
        Assert.True((await _service.CreateAsync(_other.Id, Request())).IsSuccess);
    }

    [Fact]
    public async Task Professionals_do_not_place_orders_and_incomplete_profiles_do_not_receive_them()
    {
        Assert.Equal(OrderErrors.ClientsOnly, (await _service.CreateAsync(_chefUser.Id, Request())).Error);

        // Free on the day, but without price, address or skills: not in the search, so no orders either.
        var incomplete = User.Create("Bruno", "bruno@example.com", "hash", UserRole.Professional).ProfessionalProfile!;
        incomplete.SetAvailableDate(Day, DayPeriods.All);
        var service = new OrderService(_orders, new FakeUsers([_client]), new FakeProfiles(incomplete), _unitOfWork, Fees, Clock);

        var result = await service.CreateAsync(_client.Id, Request() with { ProfessionalId = incomplete.Id });

        Assert.Equal(ProfessionalErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Other_people_do_not_find_the_order()
    {
        var id = await PlaceOrder();

        Assert.Equal(OrderErrors.NotFound, (await _service.GetAsync(_other.Id, id)).Error);
        Assert.Equal(OrderErrors.NotFound, (await _service.GetMessagesAsync(_other.Id, id)).Error);
        Assert.Equal(OrderErrors.NotFound, (await _service.SendMessageAsync(_other.Id, id, new SendMessageRequest("Oi"))).Error);
        Assert.Equal(OrderErrors.NotFound, (await _service.CancelAsync(_other.Id, id, null)).Error);
    }

    [Fact]
    public async Task Client_and_professional_talk_until_the_order_closes()
    {
        var id = await PlaceOrder();

        await _service.SendMessageAsync(_client.Id, id, new SendMessageRequest("  Olá!  "));
        await _service.SendMessageAsync(_chefUser.Id, id, new SendMessageRequest("Oi, Carla!"));
        var empty = await _service.SendMessageAsync(_client.Id, id, new SendMessageRequest("   "));

        var messages = (await _service.GetMessagesAsync(_chefUser.Id, id)).Value;
        Assert.Equal([("Olá!", _client.Id), ("Oi, Carla!", _chefUser.Id)], messages.Select(m => (m.Text, m.AuthorId)));
        Assert.Equal(["Escreva uma mensagem."], empty.Error!.Details!["text"]);

        await _service.DeclineAsync(_chefUser.Id, id, new CloseOrderRequest("Não atendo nessa data."));
        Assert.Equal(OrderErrors.Closed, (await _service.SendMessageAsync(_client.Id, id, new SendMessageRequest("E agora?"))).Error);
    }

    [Fact]
    public async Task Proposal_keeps_the_fees_and_each_side_sees_only_their_own()
    {
        var id = await PlaceOrder();

        var forChef = (await Propose(id, 120m)).Value;
        var forClient = (await _service.GetAsync(_client.Id, id)).Value;

        var chefView = Assert.Single(forChef.Proposals);
        Assert.Equal((120m, (decimal?)6m, (decimal?)114m), (chefView.ServicePrice, chefView.ProfessionalFee, chefView.ProfessionalNet));
        Assert.Null(chefView.ClientFee);
        Assert.Null(chefView.ClientTotal);

        var clientView = Assert.Single(forClient.Proposals);
        Assert.Equal(((decimal?)10m, (decimal?)130m), (clientView.ClientFee, clientView.ClientTotal));
        Assert.Null(clientView.ProfessionalFee);
        Assert.Null(clientView.ProfessionalNet);

        Assert.Equal(OrderStatus.ProposalSent, forClient.Status);
    }

    [Fact]
    public async Task Proposal_form_is_checked_in_portuguese()
    {
        var id = await PlaceOrder();

        var low = await Propose(id, 5m);
        var bad = await _service.SendProposalAsync(_chefUser.Id, id, new SendProposalRequest(4.3m, " ", null, null));

        Assert.Equal(["O valor do serviço deve ser maior que a taxa mínima do profissional (R$ 5,00)."],
            low.Error!.Details!["hourlyRate"]);
        Assert.Equal(["hourlyRate", "hours", "ingredients"], bad.Error!.Details!.Keys.Order());
    }

    [Fact]
    public async Task Proposal_price_is_hours_times_the_hourly_rate_plus_ingredients()
    {
        var id = await PlaceOrder();   // "Leva tudo" (FullService): the chef buys the ingredients

        var order = (await _service.GetAsync(_chefUser.Id, id)).Value;
        var sent = (await _service.SendProposalAsync(_chefUser.Id, id,
            new SendProposalRequest(4m, "Carnes e saladas", 180m, 120m))).Value;
        var proposal = sent.Proposals.Single();

        Assert.Equal(150m, order.Professional.HourlyRate);   // the form starts from the profile's rate
        Assert.Equal((180m, 120m, 840m), (proposal.HourlyRate, proposal.IngredientsCost, proposal.ServicePrice));
        Assert.Equal((42m, 798m), (proposal.ProfessionalFee!.Value, proposal.ProfessionalNet!.Value));   // 5% of 840
    }

    [Fact]
    public async Task Cook_only_orders_have_no_ingredients_cost()
    {
        var created = await _service.CreateAsync(_client.Id, Request() with { ServiceMode = ServiceMode.CookOnly });

        var withCost = await _service.SendProposalAsync(_chefUser.Id, created.Value.Id,
            new SendProposalRequest(4m, "Só a mão de obra", 150m, 50m));
        var withoutCost = await _service.SendProposalAsync(_chefUser.Id, created.Value.Id,
            new SendProposalRequest(4m, "Só a mão de obra", 150m, null));

        Assert.Contains("ingredientsCost", withCost.Error!.Details!.Keys);
        Assert.Equal(600m, withoutCost.Value.Proposals.Single().ServicePrice);
    }

    [Fact]
    public async Task Each_action_belongs_to_one_side()
    {
        var id = await PlaceOrder();

        var clientProposes = await _service.SendProposalAsync(_client.Id, id, new SendProposalRequest(4m, "Carnes", 100m, null));
        await Propose(id);
        var chefAccepts = await _service.AcceptProposalAsync(_chefUser.Id, id);

        Assert.Equal((ErrorType.Forbidden, "Order.ProfessionalOnly"), (clientProposes.Error!.Type, clientProposes.Error.Code));
        Assert.Equal((ErrorType.Forbidden, "Order.ClientOnly"), (chefAccepts.Error!.Type, chefAccepts.Error.Code));
    }

    [Fact]
    public async Task Rejected_proposal_lets_the_chef_send_another_and_accepting_waits_for_payment()
    {
        var id = await PlaceOrder();
        await Propose(id, 500m);

        var rejected = (await _service.RejectProposalAsync(_client.Id, id)).Value;
        Assert.Equal(OrderStatus.AwaitingProposal, rejected.Status);
        Assert.Equal(
            [OrderAction.SendMessage, OrderAction.SendProposal, OrderAction.Decline],
            (await _service.GetAsync(_chefUser.Id, id)).Value.Actions);

        await Propose(id, 400m);
        Assert.Equal(
            [OrderAction.SendMessage, OrderAction.AcceptProposal, OrderAction.RejectProposal, OrderAction.Cancel],
            (await _service.GetAsync(_client.Id, id)).Value.Actions);

        var accepted = (await _service.AcceptProposalAsync(_client.Id, id)).Value;
        Assert.Equal(OrderStatus.AwaitingPayment, accepted.Status);
        Assert.Equal([OrderAction.SendMessage, OrderAction.Pay, OrderAction.Cancel], accepted.Actions);
        Assert.Equal([OrderAction.SendMessage], (await _service.GetAsync(_chefUser.Id, id)).Value.Actions);
        Assert.Equal([ProposalStatus.Rejected, ProposalStatus.Accepted], accepted.Proposals.Select(p => p.Status));
    }

    [Fact]
    public async Task Wrong_moment_answers_with_a_portuguese_conflict()
    {
        var id = await PlaceOrder();

        var noProposal = await _service.AcceptProposalAsync(_client.Id, id);
        await Propose(id);
        var twice = await Propose(id);

        Assert.Equal("Não há proposta em aberto pra responder.", noProposal.Error!.Message);
        Assert.Equal("Já existe uma proposta esperando a resposta do cliente.", twice.Error!.Message);
        Assert.Equal(ErrorType.Conflict, twice.Error.Type);
    }

    [Fact]
    public async Task Expired_order_does_not_move_forward_but_can_be_cancelled()
    {
        var id = await PlaceOrder();
        await Propose(id);
        var later = new OrderService(_orders, new FakeUsers([_client, _chefUser]), new FakeProfiles(Chef), _unitOfWork, Fees,
            new FixedClock(new DateTimeOffset(Day.AddDays(1).ToDateTime(new TimeOnly(15, 0)), TimeSpan.Zero)));

        Assert.Equal(OrderErrors.Expired, (await later.AcceptProposalAsync(_client.Id, id)).Error);
        Assert.True((await later.GetAsync(_client.Id, id)).Value.IsExpired);
        Assert.Equal(OrderStatus.Cancelled, (await later.CancelAsync(_client.Id, id, null)).Value.Status);
    }

    [Fact]
    public async Task Cancel_and_decline_keep_the_reason()
    {
        var first = await PlaceOrder();
        var second = await PlaceOrder(_other);

        var cancelled = (await _service.CancelAsync(_client.Id, first, new CloseOrderRequest("  Mudei de ideia.  "))).Value;
        var declined = (await _service.DeclineAsync(_chefUser.Id, second, null)).Value;
        var tooLong = await _service.CancelAsync(_other.Id, second, new CloseOrderRequest(new string('a', 501)));

        Assert.Equal((OrderStatus.Cancelled, "Mudei de ideia."), (cancelled.Status, cancelled.CloseReason));
        Assert.Equal((OrderStatus.Declined, (string?)null), (declined.Status, declined.CloseReason));
        Assert.Contains("reason", tooLong.Error!.Details!.Keys);
    }

    // ---- Task 15: simulated payment ----

    private async Task<Guid> AcceptedOrder(User? client = null, DayPeriods period = DayPeriods.Evening)
    {
        var id = (await _service.CreateAsync((client ?? _client).Id, Request(period))).Value.Id;
        await Propose(id);
        await _service.AcceptProposalAsync((client ?? _client).Id, id);
        return id;
    }

    [Fact]
    public async Task Paying_confirms_the_order_and_books_only_its_period()
    {
        var id = await AcceptedOrder();
        var before = _unitOfWork.SaveCount;

        var paid = await _service.PayAsync(_client.Id, id);

        Assert.True(paid.IsSuccess);
        Assert.Equal(OrderStatus.Confirmed, paid.Value.Status);
        Assert.NotNull(paid.Value.PaidAt);
        Assert.DoesNotContain(OrderAction.Pay, paid.Value.Actions);
        Assert.Equal(DayPeriods.Evening, Chef.FindAvailableDate(Day)!.BookedPeriods);   // the afternoon stays free
        Assert.Equal(before + 1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Paying_cancels_the_other_open_orders_for_the_same_period_only()
    {
        var paidId = await AcceptedOrder();
        var samePeriod = await PlaceOrder(_other);                              // Diego, evening too
        var otherPeriod = await AcceptedOrder(_other, DayPeriods.Afternoon);    // Diego, afternoon

        await _service.PayAsync(_client.Id, paidId);

        var cancelled = (await _service.GetAsync(_other.Id, samePeriod)).Value;
        Assert.Equal((OrderStatus.Cancelled, OrderService.CompetitorPaidReason), (cancelled.Status, cancelled.CloseReason));
        Assert.Equal(OrderStatus.AwaitingPayment, (await _service.GetAsync(_other.Id, otherPeriod)).Value.Status);
    }

    [Fact]
    public async Task Only_the_client_pays_and_only_once_after_accepting()
    {
        var notAccepted = await PlaceOrder();
        var id = await AcceptedOrder(_other);

        var tooEarly = await _service.PayAsync(_client.Id, notAccepted);
        var byChef = await _service.PayAsync(_chefUser.Id, id);
        await _service.PayAsync(_other.Id, id);
        var twice = await _service.PayAsync(_other.Id, id);

        Assert.Equal("O pagamento libera depois que você aceita a proposta.", tooEarly.Error!.Message);
        Assert.Equal(ErrorType.Forbidden, byChef.Error!.Type);
        Assert.Equal("Esse pedido já foi pago.", twice.Error!.Message);
    }

    [Fact]
    public async Task Period_no_longer_free_is_not_charged()
    {
        var id = await AcceptedOrder();
        Chef.FindAvailableDate(Day)!.Book(DayPeriods.Evening);   // booked some other way since the order was made

        var result = await _service.PayAsync(_client.Id, id);

        Assert.Equal(OrderErrors.PeriodNotFree, result.Error);
    }

    [Fact]
    public async Task Losing_a_simultaneous_payment_answers_period_taken()
    {
        var id = await AcceptedOrder();
        _unitOfWork.ConflictOnNextSave = true;   // the other client's payment booked the period first

        var result = await _service.PayAsync(_client.Id, id);

        Assert.Equal(OrderErrors.PeriodTaken, result.Error);
    }

    // ---- Task 16: delivered, completed and reviewed ----

    private OrderService OnTheDay() => new(_orders, new FakeUsers([_client, _other, _chefUser]), new FakeProfiles(Chef),
        _unitOfWork, Fees, new FixedClock(new DateTimeOffset(Day.ToDateTime(new TimeOnly(20, 0)), TimeSpan.Zero)));

    [Fact]
    public async Task Paid_order_is_delivered_completed_and_reviewed_once()
    {
        var id = await AcceptedOrder();
        await _service.PayAsync(_client.Id, id);

        var tooEarly = await _service.MarkDeliveredAsync(_chefUser.Id, id);
        var service = OnTheDay();
        var delivered = await service.MarkDeliveredAsync(_chefUser.Id, id);
        var completed = await service.CompleteAsync(_client.Id, id);
        var reviewed = await service.ReviewAsync(_client.Id, id, new ReviewRequest(5, "  Comida ótima!  "));
        var twice = await service.ReviewAsync(_client.Id, id, new ReviewRequest(4, null));

        Assert.Equal("Só dá pra marcar como realizado a partir do dia do pedido.", tooEarly.Error!.Message);
        Assert.Equal(OrderStatus.Delivered, delivered.Value.Status);
        Assert.Contains(OrderAction.Review, completed.Value.Actions);
        Assert.Equal((5, "Comida ótima!"), (reviewed.Value.Review!.Rating, reviewed.Value.Review.Comment));
        Assert.DoesNotContain(OrderAction.Review, reviewed.Value.Actions);
        Assert.Equal("Esse pedido já foi avaliado.", twice.Error!.Message);
    }

    [Fact]
    public async Task Review_rules()
    {
        var id = await AcceptedOrder();
        await _service.PayAsync(_client.Id, id);

        var beforeCompleting = await _service.ReviewAsync(_client.Id, id, new ReviewRequest(5, null));
        var badRating = await _service.ReviewAsync(_client.Id, id, new ReviewRequest(6, null));
        var byChef = await _service.ReviewAsync(_chefUser.Id, id, new ReviewRequest(5, null));
        var chefCompletes = await OnTheDay().CompleteAsync(_chefUser.Id, id);

        Assert.Equal("A avaliação libera depois que você confirma que o serviço foi realizado.", beforeCompleting.Error!.Message);
        Assert.Contains("rating", badRating.Error!.Details!.Keys);
        Assert.Equal(ErrorType.Forbidden, byChef.Error!.Type);
        Assert.Equal(ErrorType.Forbidden, chefCompletes.Error!.Type);
    }

    [Fact]
    public void Each_side_gets_its_own_fee_for_the_preview()
    {
        Assert.Equal(new ServiceFeeResponse(UserRole.Client, 0.05m, 10m), _service.GetServiceFee(UserRole.Client));
        Assert.Equal(new ServiceFeeResponse(UserRole.Professional, 0.05m, 5m), _service.GetServiceFee(UserRole.Professional));
    }

    private sealed class FakeOrders : IOrderRepository
    {
        private readonly List<Order> _orders = [];

        public Task<Order?> GetAsync(Guid orderId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_orders.FirstOrDefault(o => o.Id == orderId));

        public Task<IReadOnlyList<Order>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Order>>(
                [.. _orders.Where(o => o.ClientId == userId || o.Professional.UserId == userId).OrderByDescending(o => o.UpdatedAt)]);

        public Task<IReadOnlyList<OrderMessage>> GetMessagesAsync(Guid orderId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OrderMessage>>([.. _orders.Single(o => o.Id == orderId).Messages.OrderBy(m => m.SentAt)]);

        public Task<bool> HasOpenOrderAsync(Guid clientId, Guid professionalProfileId, DateOnly date, DayPeriods period,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_orders.Any(o => o.ClientId == clientId && o.ProfessionalProfileId == professionalProfileId
                && o.Date == date && o.Period == period && o.Status is OrderStatus.AwaitingProposal
                    or OrderStatus.ProposalSent or OrderStatus.AwaitingPayment));

        public Task<IReadOnlyList<Order>> ListCompetingOpenAsync(Order order, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Order>>([.. _orders.Where(o => order.CompetesWith(o) && o.Status is
                OrderStatus.AwaitingProposal or OrderStatus.ProposalSent or OrderStatus.AwaitingPayment)]);

        public void Add(Order order) => _orders.Add(order);
    }

    private sealed class FakeUsers(IReadOnlyList<User> users) : IUserRepository
    {
        public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
            Task.FromResult<User?>(null);

        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(users.FirstOrDefault(u => u.Id == id));

        public void Add(User user) { }
    }

    private sealed class FakeProfiles(ProfessionalProfile profile) : IProfessionalProfileRepository
    {
        public Task<ProfessionalProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(profile.UserId == userId ? profile : null);

        public Task<IReadOnlyList<Skill>> GetSkillsByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Skill>>([]);

        public Task<ProfessionalProfile?> GetWithAgendaByUserIdAsync(Guid userId, DateOnly from, CancellationToken cancellationToken = default) =>
            GetByUserIdAsync(userId, cancellationToken);

        public Task<ProfessionalProfile?> GetWithAgendaByIdAsync(Guid profileId, DateOnly from, CancellationToken cancellationToken = default) =>
            Task.FromResult(profile.Id == profileId ? profile : null);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCount { get; private set; }

        /// <summary>Makes the next save fail like a row changed since it was read (another payment won).</summary>
        public bool ConflictOnNextSave { get; set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            if (ConflictOnNextSave)
            {
                ConflictOnNextSave = false;
                throw new ConcurrencyConflictException(new InvalidOperationException("row changed"));
            }

            SaveCount++;
            return Task.FromResult(1);
        }
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
