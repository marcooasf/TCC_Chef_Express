# Tarefa 6, passo 1: as regras do perfil (Domain)

Tarefa 6 do backlog: "Rotas de perfil (C#). Gravar e ler descrição, cidade, valor da hora e especialidades."

Base: main atualizada (commit 975cda5, com a autenticação e os 89 testes).
Branch de trabalho: `marco/perfil-profissional`. Atualização de 02/12: a branch passou a partir da `gabriel/search` pra evitar conflito, e este passo já está nela (commit 00a98e9). O motivo está no passo 2.

## Antes de começar: o que já existe

Muita coisa da tarefa 6 o Gabriel já deixou pronta na tarefa 2, então o trabalho é menor do que parece.

| O que precisa | Situação na main |
|---|---|
| Tabela de perfis (`professional_profiles`) | Já existe, com descrição, cidade, UF, bairro e valor da hora |
| Tabela de especialidades (`skills`) com a lista inicial | Já existe, com as 5 especialidades do planejamento |
| Ligação perfil x especialidade (`professional_skills`) | Já existe |
| Perfil criado vazio quando um Profissional se cadastra | Já existe (`User.Create`) |
| Trocar cidade e UF, com busca da localização no mapa | Já existe (`UpdateAddress` e `ProfileLocationService`) |
| Trocar descrição e valor da hora | **Falta** |
| Trocar a lista de especialidades | **Falta** |
| Rotas `GET` e `PUT` do perfil de quem está logado | **Falta** |

Ou seja: não precisa de migration nova. As tabelas já estão certas, falta só o código que grava e lê.

### Um cuidado com a branch do Gabriel

A branch `gabriel/search` (que ainda não está na main) já tem duas coisas que a tarefa 6 também usaria:

- a rota `GET /api/skills`, que lista as especialidades
- o arquivo `ProfessionalErrors.cs`, com o erro "Profissional não encontrado"

Pra não ter código repetido nem conflito na hora de juntar, a proposta é **não criar** a rota de especialidades de novo. A tarefa 6 fica só com o perfil de quem está logado. Quando o PR do Gabriel entrar na main, eu atualizo a nossa branch com ele antes de abrir o nosso PR.

## O plano em 3 passos

1. **Regras do perfil (Domain)**, este arquivo. Os métodos que mudam descrição, valor da hora e especialidades, e as regras de cada um.
2. **Caso de uso (Application)**. O que chega da tela (DTO), a validação com mensagens em português e o serviço que junta tudo: busca o perfil, aplica as mudanças, atualiza a localização se a cidade mudou e salva.
3. **Rotas (Api) e banco (Infrastructure)**. `GET /api/professionals/me` e `PUT /api/professionals/me`, só pra Profissional, usando o `[Authorize(Roles = ...)]` e o `User.GetUserId()` que entraram na autenticação.

Cada passo tem seu próprio .md e só vai pro código depois do ok de vocês.

## Passo 1: o que muda no `ProfessionalProfile`

Arquivo: `backend/src/ChefExpress.Domain/Professionals/ProfessionalProfile.cs`

A ideia é a mesma do `UpdateAddress` que o Gabriel já fez: as propriedades continuam com `private set`, então ninguém de fora troca um campo direto. Toda mudança passa por um método que confere a regra antes.

### 1. Limites e "perfil completo"

Logo abaixo do `HasAddress`, entram duas constantes e uma propriedade:

```csharp
// Mesmo tamanho que já está no banco (HasMaxLength(2000) na configuração do Gabriel).
public const int DescriptionMaxLength = 2000;

// Teto do valor da hora. Não é regra de negócio, é só pra pegar erro de digitação,
// tipo alguém escrever 15000 querendo dizer 150.
public const decimal BasePriceMax = 10_000m;

// História 2: "o perfil só aparece na busca depois que especialidades, cidade
// e valor da hora estiverem preenchidos". Essa propriedade responde exatamente isso.
// A rota GET vai devolver esse valor, e a tela pode mostrar um aviso tipo
// "complete seu perfil pra aparecer na busca".
public bool IsComplete => HasAddress && BasePrice > 0 && Skills.Count > 0;
```

### 2. Descrição e valor da hora

Os dois vêm juntos do mesmo formulário, então ficam num método só:

```csharp
public void UpdateDetails(string? description, decimal basePrice)
{
    // Descrição é opcional. Se vier só com espaços, guarda null (vazio de verdade).
    description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

    // Se passar do tamanho da coluna, o banco ia dar erro na hora de salvar.
    // Melhor barrar aqui, antes.
    if (description is { Length: > DescriptionMaxLength })
        throw new ArgumentException($"Description must have at most {DescriptionMaxLength} characters.", nameof(description));

    // Valor da hora tem que ser maior que zero e no máximo o teto.
    if (basePrice <= 0 || basePrice > BasePriceMax)
        throw new ArgumentOutOfRangeException(nameof(basePrice), basePrice, $"Base price must be greater than 0 and at most {BasePriceMax}.");

    Description = description;
    BasePrice = basePrice;
    Touch(); // atualiza o UpdatedAt, igual aos outros métodos
}
```

Por que `throw` aqui e não uma mensagem bonita pro usuário? Porque no Domain o erro é a última barreira. A validação com mensagem em português ("Informe um valor maior que zero") fica no passo 2, igual ao `AuthValidator` da autenticação. Se mesmo assim um valor errado chegar aqui, é bug no código, e o `throw` deixa isso claro.

### 3. Lista de especialidades

```csharp
public void SetSkills(IReadOnlyCollection<Skill> skills)
{
    ArgumentNullException.ThrowIfNull(skills);

    // História 2: "escolhe pelo menos uma especialidade".
    if (skills.Count == 0)
        throw new ArgumentException("A professional needs at least one skill.", nameof(skills));

    var newIds = skills.Select(s => s.Id).ToHashSet();

    // Tira as que o chef desmarcou.
    foreach (var removed in Skills.Where(s => !newIds.Contains(s.Id)).ToList())
        Skills.Remove(removed);

    // Coloca as que ele marcou agora. O currentIds.Add devolve false se o id
    // já estava na lista, então isso também ignora especialidade repetida.
    var currentIds = Skills.Select(s => s.Id).ToHashSet();
    foreach (var added in skills.Where(s => currentIds.Add(s.Id)))
        Skills.Add(added);

    Touch();
}
```

Por que não fazer simplesmente `Skills.Clear()` e adicionar tudo de novo? Funcionaria, mas o EF Core ia apagar e recriar todas as linhas da tabela `professional_skills` toda vez que o chef salvasse o perfil, mesmo sem mudar nada. Do jeito acima, ele só mexe no que realmente mudou.

O método recebe `Skill` (o objeto), e não só os ids, de propósito. Assim o Domain tem certeza de que a especialidade existe. Quem transforma os ids que vêm da tela em objetos `Skill` é o passo 2, que busca no banco e avisa se algum id não existir.

## Testes deste passo

Arquivo novo: `backend/tests/ChefExpress.UnitTests/Domain/ProfessionalProfileTests.cs`

```csharp
using ChefExpress.Domain.Professionals;
using ChefExpress.Domain.Users;

namespace ChefExpress.UnitTests.Domain;

public sealed class ProfessionalProfileTests
{
    // Especialidades "de mentira", com os mesmos ids da lista do banco.
    private static readonly Skill Barbecue = new(2, "Churrasco");
    private static readonly Skill Pastry = new(3, "Confeitaria");
    private static readonly Skill Vegan = new(5, "Comida Vegetariana/Vegana");

    // Cria um Profissional e devolve o perfil vazio que vem junto com ele.
    private static ProfessionalProfile NewProfile() =>
        User.Create("Ana", "ana@example.com", "hash", UserRole.Professional).ProfessionalProfile!;

    [Fact]
    public void Update_details_trims_description_and_sets_price()
    {
        var profile = NewProfile();

        profile.UpdateDetails("  Churrasco para festas  ", 120m);

        Assert.Equal("Churrasco para festas", profile.Description);
        Assert.Equal(120m, profile.BasePrice);
    }

    [Fact]
    public void Update_details_turns_blank_description_into_null()
    {
        var profile = NewProfile();

        profile.UpdateDetails("   ", 80m);

        Assert.Null(profile.Description);
    }

    // Zero, negativo e acima do teto: os três têm que dar erro.
    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(10_000.01)]
    public void Update_details_rejects_price_out_of_range(decimal price) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => NewProfile().UpdateDetails(null, price));

    [Fact]
    public void Update_details_rejects_too_long_description() =>
        Assert.Throws<ArgumentException>(() =>
            NewProfile().UpdateDetails(new string('a', ProfessionalProfile.DescriptionMaxLength + 1), 100m));

    // Tinha Churrasco e Confeitaria. Salvou Confeitaria, Vegana e Vegana de novo.
    // Tem que ficar Confeitaria e Vegana, sem repetir.
    [Fact]
    public void Set_skills_replaces_the_list_without_duplicates()
    {
        var profile = NewProfile();
        profile.SetSkills([Barbecue, Pastry]);

        profile.SetSkills([Pastry, Vegan, Vegan]);

        Assert.Equal([3, 5], profile.Skills.Select(s => s.Id).Order());
    }

    [Fact]
    public void Set_skills_requires_at_least_one() =>
        Assert.Throws<ArgumentException>(() => NewProfile().SetSkills([]));

    // Vai preenchendo aos poucos e confere quando o perfil fica completo.
    [Fact]
    public void Profile_is_complete_only_with_address_price_and_skill()
    {
        var profile = NewProfile();
        Assert.False(profile.IsComplete);

        profile.UpdateAddress("Recife", "PE", null);
        profile.UpdateDetails(null, 100m);
        Assert.False(profile.IsComplete); // ainda falta especialidade

        profile.SetSkills([Barbecue]);
        Assert.True(profile.IsComplete);
    }
}
```

Eu já rodei isso aqui: os 89 testes que existiam continuam passando, mais os 9 novos, total de 98. O `dotnet format` do CI também passa.

## Pra vocês decidirem neste passo

1. O teto de R$ 10.000 por hora faz sentido, ou preferem outro número (ou nenhum teto)?
2. A descrição pode ficar vazia, ou o chef tem que escrever alguma coisa? Hoje a história 2 fala em "preenche descrição", mas não diz se é obrigatória. Deixei opcional.

Com o ok, eu subo este passo pra branch e já mando o passo 2.
