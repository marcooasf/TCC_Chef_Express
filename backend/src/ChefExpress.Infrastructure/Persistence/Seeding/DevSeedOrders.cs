using ChefExpress.Domain.Orders;
using ChefExpress.Domain.Professionals;

namespace ChefExpress.Infrastructure.Persistence.Seeding;

/// <summary>An order of the demo history: already paid, delivered, completed and reviewed, some days ago.</summary>
/// <param name="Hours">Hours of the proposal; the hourly rate is the chef's profile one.</param>
/// <param name="IngredientsCost">Only with <see cref="ServiceMode.FullService"/> ("Leva tudo"); 0 otherwise.</param>
internal sealed record SeedReviewedOrder(
    string ClientEmail,
    string ChefEmail,
    int DaysAgo,
    DayPeriods Period,
    ServiceType Type,
    ServiceMode Mode,
    int Guests,
    string Description,
    decimal Hours,
    decimal IngredientsCost,
    string Included,
    int Rating,
    string? Comment);

/// <summary>A message of the order's conversation, from the client or from the chef.</summary>
internal sealed record SeedMessage(bool FromClient, string Text);

/// <summary>The order paid for today: lets the presentation show "realizado → concluído → avaliação" live.</summary>
internal sealed record SeedTodayOrder(
    string ClientEmail,
    string ChefEmail,
    DayPeriods Period,
    ServiceType Type,
    ServiceMode Mode,
    int Guests,
    string Description,
    decimal Hours,
    decimal IngredientsCost,
    string Included,
    IReadOnlyList<SeedMessage> Messages);

/// <summary>
/// Demo orders for development and the presentation (never production). Built through the real domain methods,
/// so they follow the same rules as the app. Helena, Patrícia and Eduardo get no reviews on purpose: the search shows
/// both "Novo na plataforma" and real averages.
/// </summary>
internal static class DevSeedOrders
{
    private const string Carla = "cliente" + DevSeedData.EmailDomain;
    private const string Diego = "cliente2" + DevSeedData.EmailDomain;
    private const string Ana = "chef" + DevSeedData.EmailDomain;
    private const string Bruno = "chef.churrasco" + DevSeedData.EmailDomain;
    private const string Juliana = "chef.confeitaria" + DevSeedData.EmailDomain;
    private const string Marcos = "chef.gaspar" + DevSeedData.EmailDomain;
    private const string Rafael = "chef.premium" + DevSeedData.EmailDomain;

    private const DayPeriods Morning = DayPeriods.Morning, Afternoon = DayPeriods.Afternoon, Evening = DayPeriods.Evening;
    private const ServiceType Meals = ServiceType.WeeklyMeals, Event = ServiceType.Event;
    private const ServiceMode CookOnly = ServiceMode.CookOnly, FullService = ServiceMode.FullService;

    /// <summary>Created once per chef (only while the chef has no review at all).</summary>
    public static IReadOnlyList<SeedReviewedOrder> History { get; } =
    [
        // Ana: 5, 5 and 4 -> 4.7
        new(Carla, Ana, 30, Morning, Meals, FullService, 2, "Marmitas da semana para duas pessoas, sem lactose.",
            3m, 90m, "Frango, tilápia, arroz integral, legumes e embalagens.", 5,
            "Marmitas impecáveis, tudo bem temperado e embalado. Já pedi de novo!"),
        new(Diego, Ana, 16, Evening, Event, CookOnly, 8, "Jantar de aniversário em casa.",
            4m, 0m, "Mão de obra; ingredientes por conta do cliente.", 5,
            "Jantar perfeito. Pontual, organizada e deixou a cozinha limpa."),
        new(Carla, Ana, 9, Morning, Meals, FullService, 2, "Marmitas da semana, almoço e janta.",
            3m, 80m, "Carnes, legumes da estação e embalagens.", 4,
            "Muito boas, só achei as porções um pouco pequenas."),

        // Juliana: 5 and 4 -> 4.5
        new(Carla, Juliana, 20, Afternoon, Event, FullService, 30, "Bolo e doces para o aniversário de 15 anos.",
            4m, 150m, "Bolo de dois andares, 100 docinhos e embalagens.", 5,
            "O bolo ficou lindo e delicioso, os convidados amaram."),
        new(Diego, Juliana, 11, Afternoon, Meals, FullService, 3, "Lanches veganos para a semana.",
            3m, 60m, "Bolos, cookies e pães veganos.", 4,
            "Tudo gostoso. Entregou um pouco depois do combinado."),

        // Bruno: 4
        new(Diego, Bruno, 25, Afternoon, Event, FullService, 40, "Churrasco da firma.",
            5m, 600m, "Carnes, linguiça, pão de alho, carvão e equipe de apoio.", 4,
            "Churrasco excelente e equipe atenciosa. Só faltou um pouco de farofa."),

        // Marcos: 5 and 5 -> 5.0
        new(Carla, Marcos, 18, Morning, Meals, FullService, 1, "Marmitas caseiras da semana.",
            3m, 70m, "Feijão, arroz, carne de panela e salada.", 5,
            "Comida caseira de verdade, lembra a da minha avó."),
        new(Diego, Marcos, 6, Morning, Meals, CookOnly, 2, "Marmitas com os ingredientes que eu já tinha.",
            3m, 0m, "Mão de obra.", 5, null),

        // Rafael: 5
        new(Carla, Rafael, 40, Evening, Event, FullService, 80, "Jantar de casamento.",
            5m, 2000m, "Menu de três tempos, louça e equipe de salão.", 5,
            "Casamento impecável, todos os convidados elogiaram a comida."),
    ];

    /// <summary>Created each day while the client has no paid order with this chef for today.</summary>
    public static SeedTodayOrder Today { get; } = new(
        Carla, Ana, Evening, Event, FullService, 6, "Jantar de aniversário da minha mãe, para 6 pessoas.",
        3m, 120m, "Entrada, prato principal com peixe, sobremesa e ingredientes.",
        [
            new(true, "Oi Ana! Queria um jantar para o aniversário da minha mãe, hoje à noite. Ela adora peixe."),
            new(false, "Oi Carla! Faço sim: entrada, peixe assado e uma sobremesa. Já te mando a proposta."),
            new(true, "Perfeito, aceitei e já paguei. Até mais tarde!"),
        ]);
}
