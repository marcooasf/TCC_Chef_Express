using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;

namespace ChefExpress.Infrastructure.Persistence.Seeding;

/// <summary>
/// A day relative to the day the seed runs: the periods offered, and the ones already booked
/// (always inside <paramref name="Periods"/>).
/// </summary>
internal sealed record SeedDate(int DaysFromToday, DayPeriods Booked = DayPeriods.None, DayPeriods Periods = DayPeriods.All);

internal sealed record SeedProfile(
    string Description,
    string City,
    string State,
    string? Neighborhood,
    decimal BasePrice,
    int[] SkillIds,
    SeedDate[] Dates,
    double? Latitude = null,
    double? Longitude = null,
    string? Photo = null)
{
    /// <summary>Photos live in the front-end (frontend/public/images/chefs); missing files show initials.</summary>
    public const string PhotoFolder = "/images/chefs/";

    public string? PhotoUrl => Photo is null ? null : PhotoFolder + Photo;
}

/// <param name="Scenario">What this account is for (shown in the README table).</param>
/// <param name="Profile">Null = professional who just signed up (empty profile) or a client.</param>
internal sealed record SeedAccount(
    string Name,
    string Email,
    UserRole Role,
    string Scenario,
    SeedProfile? Profile = null);

/// <summary>
/// Fixed test accounts for development (never production). Dates are relative to "today", so the
/// agenda never goes stale. Coordinates are approximate city/neighbourhood centres, set directly so
/// the seed needs no network (no geocoding call).
/// Skill ids come from SkillConfiguration: 1 Marmitas Semanais, 2 Churrasco, 3 Confeitaria,
/// 4 Jantar Executivo, 5 Comida Vegetariana/Vegana.
/// </summary>
internal static class DevSeedData
{
    public const string Password = "Senha123";
    public const string EmailDomain = "@chefexpress.dev";

    private const int Marmitas = 1, Churrasco = 2, Confeitaria = 3, JantarExecutivo = 4, Vegetariana = 5;

    private const DayPeriods Morning = DayPeriods.Morning, Afternoon = DayPeriods.Afternoon, Evening = DayPeriods.Evening;

    /// <summary>Day most professionals are free: use it to test the date filter.</summary>
    public const int SharedDay = 7;

    public static IReadOnlyList<SeedAccount> Accounts { get; } =
    [
        // ---- Clients ----
        new("Carla Mendes", "cliente" + EmailDomain, UserRole.Client,
            "Cliente principal: busca, pedidos, pagamento e avaliação"),
        new("Diego Ramos", "cliente2" + EmailDomain, UserRole.Client,
            "Segundo cliente: dois clientes disputando a mesma data, conversas separadas"),

        // ---- Professionals: complete profiles around Blumenau (proximity search) ----
        new("Ana Souza", "chef" + EmailDomain, UserRole.Professional,
            "Profissional principal: perfil completo, várias datas livres; no dia 10 só a manhã está reservada",
            new("Marmitas fitness e jantares executivos para pequenos grupos. Cardápio combinado a cada semana.",
                "Blumenau", "SC", "Centro", 180m, [Marmitas, JantarExecutivo],
                // Day 10: the morning is booked, the afternoon and the evening are still free (booking by period).
                [new(3, Periods: Morning), new(5), new(SharedDay, Periods: Evening), new(10, Booked: Morning), new(14), new(21)], -26.919, -49.066, Photo: "ana-souza.jpg")),
        new("Bruno Costa", "chef.churrasco" + EmailDomain, UserRole.Professional,
            "Data já reservada: não aparece na data compartilhada, aparece nas outras",
            new("Churrasqueiro para festas e confraternizações, com equipe de apoio.",
                "Blumenau", "SC", "Velha", 350m, [Churrasco],
                [new(SharedDay, Booked: DayPeriods.All), new(14), new(28)], -26.918, -49.093, Photo: "bruno-costa.jpg")),
        new("Juliana Alves", "chef.confeitaria" + EmailDomain, UserRole.Professional,
            "Duas habilidades; bairro diferente na mesma cidade",
            new("Bolos, doces finos e opções veganas para aniversários e casamentos.",
                "Blumenau", "SC", "Garcia", 120m, [Confeitaria, Vegetariana],
                [new(4), new(SharedDay, Periods: Morning | Afternoon), new(12)], -26.950, -49.075, Photo: "juliana-alves.jpg")),
        new("Marcos Lima", "chef.gaspar" + EmailDomain, UserRole.Professional,
            "Cidade vizinha (~11 km): busca por raio; o mais barato",
            new("Marmitas caseiras da semana, entrega combinada.",
                "Gaspar", "SC", null, 90m, [Marmitas],
                [new(2, Periods: Morning), new(SharedDay, Periods: Morning), new(9)], -26.931, -48.958, Photo: "marcos-lima.jpg")),
        new("Helena Schmitt", "chef.pomerode" + EmailDomain, UserRole.Professional,
            "Mais longe (~23 km): fica fora de um raio pequeno",
            new("Cozinha alemã e churrasco para eventos de até 80 pessoas.",
                "Pomerode", "SC", null, 600m, [JantarExecutivo, Churrasco],
                [new(SharedDay), new(15)], -26.740, -49.177, Photo: "helena-schmitt.jpg")),

        // ---- Professionals: price and location filters ----
        new("Rafael Duarte", "chef.premium" + EmailDomain, UserRole.Professional,
            "Preço alto (casamentos), ~91 km: testa o preço máximo; todas as habilidades",
            new("Chef de eventos: casamentos e jantares para até 200 convidados.",
                "Florianópolis", "SC", "Centro", 1500m,
                [Marmitas, Churrasco, Confeitaria, JantarExecutivo, Vegetariana],
                [new(SharedDay), new(30), new(45)], -27.595, -48.548, Photo: "rafael-duarte.jpg")),
        new("Patrícia Nunes", "chef.saopaulo" + EmailDomain, UserRole.Professional,
            "Outro estado (SP): filtro por UF",
            new("Culinária vegetariana e vegana, marmitas e jantares.",
                "São Paulo", "SP", "Pinheiros", 250m, [Vegetariana, Marmitas],
                [new(SharedDay), new(8)], -23.567, -46.693, Photo: "patricia-nunes.jpg")),

        // ---- Professionals: edge cases ----
        new("Lúcia Ferreira", "chef.ocupado" + EmailDomain, UserRole.Professional,
            "Agenda toda reservada: nunca aparece quando há filtro de data",
            new("Marmitas semanais tradicionais.",
                "Blumenau", "SC", "Centro", 150m, [Marmitas],
                [new(SharedDay, Booked: DayPeriods.All), new(14, Booked: DayPeriods.All)], -26.921, -49.064, Photo: "lucia-ferreira.jpg")),
        new("Tiago Rocha", "chef.sem-agenda" + EmailDomain, UserRole.Professional,
            "Só datas passadas: sem disponibilidade futura",
            new("Churrasco e costela fogo de chão.",
                "Blumenau", "SC", "Itoupava", 200m, [Churrasco],
                [new(-10), new(-3)], -26.828, -49.083, Photo: "tiago-rocha.jpg")),
        new("Eduardo Pires", "chef.sem-mapa" + EmailDomain, UserRole.Professional,
            "Sem coordenadas (falha no mapa): só aparece pelo filtro de cidade; nome com acento",
            new("Jantares executivos e coffee breaks corporativos.",
                "Jaraguá do Sul", "SC", null, 220m, [JantarExecutivo],
                [new(SharedDay), new(11)], Photo: "eduardo-pires.jpg")),
        new("Fernanda Dias", "chef.novo" + EmailDomain, UserRole.Professional,
            "Acabou de se cadastrar: perfil vazio, não deve aparecer na busca"),
    ];
}
