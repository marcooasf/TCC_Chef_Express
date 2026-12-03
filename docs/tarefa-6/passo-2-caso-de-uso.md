# Tarefa 6, passo 2: o caso de uso do "Meu Perfil" (Application)

Base: a branch `marco/perfil-profissional` agora parte da `gabriel/search` (commit bd04c9d), e não mais da main. Explico o motivo logo abaixo.

## Por que a base mudou

O passo 1 dava conflito com a branch do Gabriel: os dois mexem no `ProfessionalProfile.cs`, no mesmo pedaço do arquivo (ele colocou a foto de perfil, a gente colocou descrição, preço e especialidades). Testei aqui e o Git não conseguiu juntar sozinho.

Partindo da branch dele, esse conflito simplesmente não existe, e de quebra a gente já usa o que ele fez:

- `ProfessionalErrors.NotFound` (o erro "Profissional não encontrado")
- `SkillResponse` (id e nome da especialidade, o mesmo formato que a rota `GET /api/skills` dele devolve)
- `PhotoUrl` no perfil

Quando o PR do Gabriel entrar na main, o nosso PR vai mostrar só os nossos commits. Até lá, a gente não abre PR, só vai adiantando.

O passo 1 já está nessa branch (commit 00a98e9), igual ao que vocês viram no .md anterior. Com a base nova são 132 testes passando, contando os do Gabriel.

## O que entra neste passo

Quatro arquivos novos na pasta `backend/src/ChefExpress.Application/Professionals/MyProfile/`, um arquivo novo em `Abstractions/Persistence/` e uma linha no `DependencyInjection.cs`. A estrutura é a mesma da autenticação:

| Autenticação (tarefa 4) | Meu Perfil (tarefa 6) |
|---|---|
| `AuthDtos.cs` | `MyProfileDtos.cs` |
| `AuthValidator.cs` | `MyProfileValidator.cs` |
| `IAuthService.cs` / `AuthService.cs` | `IMyProfileService.cs` / `MyProfileService.cs` |
| `IUserRepository.cs` | `IProfessionalProfileRepository.cs` |

### 1. O que entra e o que sai (DTOs)

Arquivo: `MyProfileDtos.cs`

```csharp
// O que a tela manda no PUT. A tela sempre manda o formulário inteiro,
// então todo campo é trocado. Os campos aceitam null só pra o validador
// conseguir responder "Informe o valor da hora" em vez de um erro genérico.
public sealed record UpdateMyProfileRequest(
    string? Description,
    decimal? BasePrice,
    string? City,
    string? State,
    string? Neighborhood,
    IReadOnlyList<int>? SkillIds);   // só os ids, ex: [2, 3]

// O que a tela recebe de volta, no GET e no PUT.
public sealed record MyProfileResponse(
    Guid Id,
    string Name,
    string? PhotoUrl,
    string? Description,
    string City,
    string State,
    string? Neighborhood,
    decimal BasePrice,
    IReadOnlyList<SkillResponse> Skills,  // id e nome, igual à rota do Gabriel
    bool IsComplete,     // false = ainda não aparece na busca
    bool HasLocation,    // false = o mapa não achou a cidade (a busca por cidade funciona mesmo assim)
    DateTime UpdatedAt)
{
    // Monta a resposta a partir do perfil. As especialidades vão em ordem alfabética.
    public static MyProfileResponse From(ProfessionalProfile profile) => new(
        profile.Id,
        profile.User.Name,
        profile.PhotoUrl,
        profile.Description,
        profile.City,
        profile.State,
        profile.Neighborhood,
        profile.BasePrice,
        [.. profile.Skills.OrderBy(s => s.Name).Select(s => new SkillResponse(s.Id, s.Name))],
        profile.IsComplete,
        profile.Location is not null,
        profile.UpdatedAt);
}
```

O `IsComplete` e o `HasLocation` servem pra tela do Lucas mostrar avisos tipo "complete seu perfil pra aparecer na busca" ou "não achamos sua cidade no mapa".

### 2. Validação com mensagem em português

Arquivo: `MyProfileValidator.cs`. Mesmo jeito do `AuthValidator`: junta todos os erros num dicionário, com a chave igual ao nome do campo no JSON. Assim a tela consegue mostrar cada erro embaixo do campo certo.

```csharp
internal static class MyProfileValidator
{
    public const int CityMaxLength = 100;          // mesmo tamanho da coluna no banco
    public const int NeighborhoodMaxLength = 100;

    public static Dictionary<string, string[]> Validate(UpdateMyProfileRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        // Descrição é opcional, só não pode passar do tamanho.
        if (request.Description?.Trim() is { Length: > ProfessionalProfile.DescriptionMaxLength })
            errors["description"] = [$"A descrição deve ter no máximo {ProfessionalProfile.DescriptionMaxLength} caracteres."];

        // Valor da hora: obrigatório, maior que zero, até o teto, e no máximo 2 casas (centavos).
        if (request.BasePrice is not { } price)
            errors["basePrice"] = ["Informe o valor da hora."];
        else if (price <= 0)
            errors["basePrice"] = ["O valor da hora deve ser maior que zero."];
        else if (price > ProfessionalProfile.BasePriceMax)
            errors["basePrice"] = [$"O valor da hora deve ser no máximo R$ {ProfessionalProfile.BasePriceMax:0}."];
        else if (decimal.Round(price, 2) != price)
            errors["basePrice"] = ["Use no máximo duas casas decimais (centavos)."];

        // Cidade: obrigatória.
        var city = request.City?.Trim();
        if (string.IsNullOrEmpty(city))
            errors["city"] = ["Informe a cidade onde você atende."];
        else if (city.Length > CityMaxLength)
            errors["city"] = [$"A cidade deve ter no máximo {CityMaxLength} caracteres."];

        // UF: tem que ser uma das 27. Aceita minúscula ("sp" vira "SP").
        if (!BrazilianStates.IsValid(request.State?.Trim().ToUpperInvariant() ?? string.Empty))
            errors["state"] = ["Escolha a UF (por exemplo, SP)."];

        // Bairro: opcional.
        if (request.Neighborhood?.Trim() is { Length: > NeighborhoodMaxLength })
            errors["neighborhood"] = [$"O bairro deve ter no máximo {NeighborhoodMaxLength} caracteres."];

        // Especialidades: pelo menos uma (história 2).
        if (request.SkillIds is not { Count: > 0 })
            errors["skillIds"] = ["Escolha pelo menos uma especialidade."];
        else if (request.SkillIds.Any(id => id <= 0))
            errors["skillIds"] = ["Especialidade inválida."];

        return errors;
    }
}
```

Repara que aqui as regras são as mesmas do passo 1. A diferença é o objetivo: no passo 1 o Domain se protege (erro = bug), aqui a gente explica pro usuário o que ele errou.

### 3. O repositório (só a interface)

Arquivo: `Abstractions/Persistence/IProfessionalProfileRepository.cs`

```csharp
public interface IProfessionalProfileRepository
{
    // Busca o perfil pelo id do USUÁRIO (o que vem no token), já com o nome e as especialidades.
    // Devolve null se esse usuário não tiver perfil (por exemplo, se for Cliente).
    Task<ProfessionalProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    // Transforma os ids que vieram da tela em especialidades de verdade.
    // Id que não existe no banco simplesmente não volta.
    Task<IReadOnlyList<Skill>> GetSkillsByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);
}
```

Por que não usar o repositório de busca do Gabriel? Porque o dele é só leitura (`AsNoTracking`), feito pra listar rápido. Aqui a gente precisa carregar o perfil, mudar e salvar. Misturar os dois deixaria o dele mais confuso.

### 4. O serviço que junta tudo

Arquivo: `MyProfileService.cs`

```csharp
internal sealed class MyProfileService(
    IProfessionalProfileRepository profiles,
    IProfileLocationService locationService,   // o do Gabriel, que consulta o mapa
    IUnitOfWork unitOfWork) : IMyProfileService
{
    // GET: só lê e devolve.
    public async Task<Result<MyProfileResponse>> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        return profile is null ? ProfessionalErrors.NotFound : MyProfileResponse.From(profile);
    }

    // PUT: valida, aplica e salva.
    public async Task<Result<MyProfileResponse>> UpdateAsync(
        Guid userId, UpdateMyProfileRequest request, CancellationToken cancellationToken = default)
    {
        // 1. Formulário com erro? Devolve tudo de uma vez, sem nem ir no banco.
        var errors = MyProfileValidator.Validate(request);
        if (errors.Count > 0)
            return Error.Validation(errors);

        // 2. Acha o perfil de quem está logado.
        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null)
            return ProfessionalErrors.NotFound;

        // 3. Confere se todas as especialidades existem. Distinct tira id repetido,
        //    então se a tela mandar [2, 2] não dá erro à toa.
        var skillIds = request.SkillIds!.Distinct().ToList();
        var skills = await profiles.GetSkillsByIdsAsync(skillIds, cancellationToken);
        if (skills.Count != skillIds.Count)
            return Error.Validation(new Dictionary<string, string[]>
            {
                ["skillIds"] = ["Uma ou mais especialidades não existem. Atualize a página e tente de novo."]
            });

        // 4. Aplica as mudanças usando os métodos do passo 1.
        profile.UpdateDetails(request.Description, request.BasePrice!.Value);
        profile.SetSkills(skills);

        // 5. Só consulta o mapa se o endereço mudou de verdade (o UpdateAddress devolve true/false).
        //    Se o mapa falhar, o perfil é salvo mesmo assim, só fica sem localização.
        if (profile.UpdateAddress(request.City!, request.State!, request.Neighborhood))
            await locationService.RefreshLocationAsync(profile, cancellationToken);

        // 6. Salva tudo de uma vez.
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return MyProfileResponse.From(profile);
    }
}
```

E no `DependencyInjection.cs` da Application, uma linha nova:

```csharp
services.AddScoped<IMyProfileService, MyProfileService>();
```

### 5. Um pedacinho do passo 3 que já precisou entrar

Os testes do Gabriel conferem se toda dependência está registrada. Como o serviço pede um `IProfessionalProfileRepository`, esses testes quebravam sem a implementação. Então já entrou o repositório de verdade (Infrastructure), que é curto:

```csharp
internal sealed class ProfessionalProfileRepository(AppDbContext db) : IProfessionalProfileRepository
{
    // Sem AsNoTracking de propósito: o serviço muda o perfil e depois salva.
    // Os Include trazem junto o usuário (pro nome) e as especialidades.
    public Task<ProfessionalProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        db.ProfessionalProfiles
            .Include(p => p.User)
            .Include(p => p.Skills)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Skill>> GetSkillsByIdsAsync(
        IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default) =>
        await db.Skills.Where(s => ids.Contains(s.Id)).ToListAsync(cancellationToken);
}
```

Registrado no `DependencyInjection.cs` da Infrastructure, logo abaixo do repositório de busca do Gabriel.

## Testes deste passo

Arquivo novo: `backend/tests/ChefExpress.UnitTests/Application/MyProfileServiceTests.cs`. Usa repositório, mapa e banco "de mentira" (igual aos testes do `AuthService`), então roda sem MariaDB.

| Teste | O que confere |
|---|---|
| `Get_returns_the_empty_profile_of_a_new_professional` | Chef recém cadastrado recebe o perfil vazio, com `IsComplete = false` |
| `Get_for_a_user_without_profile_is_not_found` | Usuário sem perfil recebe 404 |
| `Update_saves_everything_and_completes_the_profile` | Salva tudo, UF "pe" vira "PE", especialidade repetida não duplica, perfil fica completo |
| `Same_address_does_not_call_the_map_service_again` | Trocar só o preço não consulta o mapa de novo |
| `Map_failure_still_saves_the_profile` | Mapa fora do ar não impede de salvar |
| `Unknown_skill_is_a_validation_error_and_nothing_is_saved` | Especialidade 99 (não existe) dá erro e não salva nada |
| `Invalid_form_lists_every_problem_in_portuguese` | Formulário todo errado devolve os 4 erros juntos |
| `Price_too_high_or_with_more_than_two_decimals_is_rejected` | R$ 10.000,01 e 99,999 são recusados |

Resultado: 132 testes passando e `dotnet format` ok. Está tudo na branch (commit d804740).

## Pra vocês decidirem neste passo

1. A ideia do PUT com o formulário inteiro (em vez de uma rota pra cada campo) está boa pra tela do Lucas?
2. Faltam ainda as duas perguntas do passo 1: o teto de R$ 10.000 e se a descrição é obrigatória.

O próximo e último passo é o controller com as rotas `GET` e `PUT /api/professionals/me`, que é curto. Ele também não depende do PR do Gabriel, então dá pra seguir.
