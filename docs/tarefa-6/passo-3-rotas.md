# Tarefa 6, passo 3: as rotas do "Meu Perfil" (Api)

Base: branch `marco/perfil-profissional`, já com a main juntada (PR #8 do Gabriel). O passo 1 e o passo 2 estão nela, então este é o último passo antes de abrir o PR pra main.

## O que já está pronto e só falta ligar

Quase tudo que a rota precisa já existe. O passo 3 é só a "porta de entrada" HTTP:

| Peça | Onde está | De quem |
|---|---|---|
| `IMyProfileService` com `GetAsync` e `UpdateAsync` | Application, passo 2 | nosso |
| `MyProfileResponse` e `UpdateMyProfileRequest` | Application, passo 2 | nosso |
| `ProfessionalProfileRepository` (banco) | Infrastructure, passo 2 | nosso |
| `User.GetUserId()` (lê o id do token) | `ClaimsPrincipalExtensions` | autenticação |
| `[Authorize(Roles = ...)]` funcionando com o token | `RoleAuthorizationTests` prova isso | autenticação |
| `this.ToProblem(error)` (transforma erro em resposta 400/404) | `ResultExtensions` | Gabriel |
| `GET /api/skills` (lista de especialidades pra tela) | `SkillsController` | Gabriel |

Ou seja: não precisa de migration, não precisa de serviço novo e não precisa registrar nada no `DependencyInjection`. O `IMyProfileService` já está registrado desde o passo 2.

## O que entra neste passo

1. Um arquivo novo: `backend/src/ChefExpress.Api/Controllers/MyProfileController.cs`
2. Exemplos de GET e PUT no `backend/src/ChefExpress.Api/ChefExpress.Api.http`
3. Um ajuste nos passos 1 e 2, que o grupo decidiu agora: descrição obrigatória (seção 0 logo abaixo)
4. Teste de verdade no MariaDB pelo Scalar

## 0. Ajustes decididos nas perguntas abertas

### Descrição passa a ser obrigatória

Decisão do grupo: o chef tem que escrever alguma coisa sobre ele. Muda em dois lugares, seguindo a mesma ideia dos passos anteriores (o Domain se protege, a Application explica pro usuário).

No Domain, `ProfessionalProfile.UpdateDetails`:

```csharp
public void UpdateDetails(string description, decimal basePrice)
{
    // Antes: descrição vazia virava null. Agora vazia é erro.
    ArgumentException.ThrowIfNullOrWhiteSpace(description);
    description = description.Trim();

    if (description.Length > DescriptionMaxLength)
        throw new ArgumentException(...);   // igual a antes
    ...
}
```

Na validação, `MyProfileValidator`:

```csharp
var description = request.Description?.Trim();
if (string.IsNullOrEmpty(description))
    errors["description"] = ["Conte um pouco sobre você e o seu trabalho."];
else if (description.Length > ProfessionalProfile.DescriptionMaxLength)
    errors["description"] = [$"A descrição deve ter no máximo {ProfessionalProfile.DescriptionMaxLength} caracteres."];
```

A propriedade `Description` continua `string?`, porque o perfil nasce vazio no cadastro (sem descrição, sem preço). Também não precisa mudar o `IsComplete` nem a busca do Gabriel: o único jeito de um perfil ganhar valor da hora é salvando o formulário, e agora o formulário não salva sem descrição. Então todo perfil que aparece na busca já tem descrição.

Testes que mudam:

- `Update_details_turns_blank_description_into_null` vira `Update_details_rejects_blank_description` (espera erro)
- `Update_details_rejects_price_out_of_range` passa a mandar uma descrição, pra testar só o preço
- `Invalid_form_lists_every_problem_in_portuguese` passa a esperar 5 erros (entra `description`)

### Teto do valor da hora continua R$ 10.000

Decisão do grupo: fica como está. O campo é **valor da hora**, então o preço de um evento grande já pode passar bastante disso (um casamento de 8 horas chegaria a R$ 80.000). Não muda nada no código.

Se no futuro o grupo quiser cobrar **por evento** (pacote fechado de casamento, por exemplo), isso é outro campo e outra história, não dá pra resolver só aumentando o teto.

## 1. O controller

Arquivo: `backend/src/ChefExpress.Api/Controllers/MyProfileController.cs`

```csharp
using ChefExpress.Api.Extensions;
using ChefExpress.Application.Abstractions.Authentication;
using ChefExpress.Application.Professionals.MyProfile;
using ChefExpress.Domain.Users;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChefExpress.Api.Controllers;

// Tudo aqui é sempre sobre o Profissional que está logado. Por isso a rota termina em "me"
// e não recebe id: o id vem do token, então ninguém consegue mexer no perfil de outra pessoa.
[ApiController]
[Route("api/professionals/me")]
[Produces("application/json")]
[Authorize(Roles = nameof(UserRole.Professional))]   // sem token = 401, Cliente = 403
public sealed class MyProfileController(IMyProfileService myProfile) : ControllerBase
{
    /// <summary>Perfil do Profissional logado, pra tela "Meu Perfil".</summary>
    [HttpGet]
    [ProducesResponseType<MyProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        // Mesmo jeito do AuthController.Me: se o token não tiver o id, trata como não logado.
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        var result = await myProfile.GetAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error);
    }

    /// <summary>
    /// Salva o formulário inteiro: descrição, valor da hora, cidade, UF, bairro e especialidades.
    /// Erros de preenchimento voltam por campo, em português.
    /// </summary>
    [HttpPut]
    [ProducesResponseType<MyProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(UpdateMyProfileRequest request, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        var result = await myProfile.UpdateAsync(userId, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error);
    }
}
```

### Por que cada coisa está assim

- **`[Authorize(Roles = ...)]` na classe, e não em cada método.** As duas rotas são só pra Profissional. Colocando uma vez na classe, uma rota nova que alguém criar aqui no futuro já nasce protegida.
- **`nameof(UserRole.Professional)` em vez de escrever `"Professional"`.** Se alguém renomear o enum, o compilador avisa. Com o texto solto, a rota ia passar a recusar todo mundo sem dar erro nenhum.
- **401 e 403 não passam pelo nosso código.** Quem responde é o próprio ASP.NET, antes de entrar no método. Sem token (ou token vencido) dá 401; token de Cliente dá 403.
- **O `if (User.GetUserId() ...)` ainda é necessário?** Na prática o token sempre tem o id, mas o compilador não sabe disso. Em vez de usar `!` e torcer, a gente responde 401, igual ao `AuthController.Me`.
- **Quando dá 404?** Só se um Profissional não tiver perfil no banco. Isso não deveria acontecer, porque o `User.Create` já cria o perfil vazio no cadastro. Mas se acontecer, a resposta é "Profissional não encontrado" (o `ProfessionalErrors.NotFound` do Gabriel), e não um erro 500.
- **400 com erro por campo.** O `ToProblem` monta o mesmo formato que a tela já trata no cadastro: `errors.basePrice`, `errors.city`, `errors.skillIds` e assim por diante, cada um com a mensagem em português do `MyProfileValidator`.
- **PUT devolve o perfil salvo (200), e não 204 vazio.** Assim a tela já recebe o `IsComplete` e o `HasLocation` atualizados e pode mostrar o aviso certo sem fazer outro GET.
- **Comentários `/// <summary>` em português.** Ficam no controller (decisão do grupo), porque viram a descrição de cada rota no Scalar, igual no `AuthController`.

### Não briga com a rota pública do Gabriel?

O `ProfessionalsController` do Gabriel tem `GET /api/professionals/{id:guid}`. Como o `{id}` dele só aceita Guid, a palavra `me` nunca cai nessa rota. E mesmo sem essa restrição, o ASP.NET sempre prefere a rota com texto fixo (`me`) à rota com parâmetro. Então `/api/professionals/me` vai sempre pro nosso controller.

### Por que um controller separado, e não métodos novos no `ProfessionalsController`?

O do Gabriel é público (busca e perfil público, sem login) e depende do serviço de busca. O nosso é só pra Profissional logado e depende de outro serviço. Juntar os dois ia obrigar a colocar `[Authorize]` método por método e misturar duas responsabilidades no mesmo arquivo. Separado, cada um tem uma regra de acesso só.

## 2. Exemplos no `ChefExpress.Api.http`

No final do arquivo, depois dos exemplos da busca. O login usado é de um Profissional, porque o do exemplo atual (Maria) é Cliente e levaria 403:

```http
### Cadastro de um Profissional (pra testar o Meu Perfil)
# @name registerChef
POST {{api}}/api/auth/register
Content-Type: application/json

{
  "name": "João Churrasqueiro",
  "email": "joao@example.com",
  "password": "senhaSegura1",
  "role": "Professional"
}

### Meu Perfil: ler (perfil vazio logo depois do cadastro, isComplete = false)
GET {{api}}/api/professionals/me
Authorization: Bearer {{registerChef.response.body.accessToken}}

### Meu Perfil: salvar (ids das especialidades vêm do GET /api/skills)
PUT {{api}}/api/professionals/me
Authorization: Bearer {{registerChef.response.body.accessToken}}
Content-Type: application/json

{
  "description": "Churrasco para festas e eventos de até 50 pessoas.",
  "basePrice": 150.00,
  "city": "Blumenau",
  "state": "SC",
  "neighborhood": "Centro",
  "skillIds": [2, 4]
}
```

Obs.: se o João já estiver cadastrado, o register devolve 409. Aí é só trocar o e-mail ou fazer login com ele.

## 3. Testes

### Automáticos

Decisão do grupo: o teste do controller fica pra uma tarefa futura. Neste passo só mudam os testes da seção 0. O motivo de não testar o controller agora: O controller não tem regra nenhuma: ele só pega o id do token, chama o serviço e converte a resposta. Tudo que pode dar errado já está testado:

- as regras do perfil, no passo 1 (`ProfessionalProfileTests`)
- validação, especialidade que não existe, mapa fora do ar etc., no passo 2 (`MyProfileServiceTests`)
- que um token de Profissional passa e um de Cliente é barrado, no `RoleAuthorizationTests`

Pra testar o controller em si, seria preciso um projeto de testes de integração (`WebApplicationFactory` subindo a API inteira). Hoje o grupo só tem o `ChefExpress.UnitTests`. Acho que vale a pena ter esse projeto, mas como tarefa separada, pra não crescer este PR.

### Manual, no MariaDB pelo Scalar (`/scalar`)

Roteiro que eu vou seguir, com o resultado esperado:

| # | O que fazer | Esperado |
|---|---|---|
| 1 | `GET /api/professionals/me` sem token | 401 |
| 2 | Mesmo GET com token de Cliente | 403 |
| 3 | Mesmo GET com token de Profissional recém cadastrado | 200, perfil vazio, `isComplete: false` |
| 4 | `PUT` com tudo vazio | 400 com erro em `description`, `basePrice`, `city`, `state` e `skillIds` |
| 5 | `PUT` com `skillIds: [99]` | 400, "Uma ou mais especialidades não existem..." |
| 6 | `PUT` completo com `skillIds: [2, 4]` | 200, `isComplete: true`, `hasLocation: true` |
| 7 | `PUT` de novo trocando pra `skillIds: [3]` | 200, só Confeitaria; conferir no banco que a tabela `professional_skills` ficou com uma linha só |
| 8 | `GET /api/professionals` (busca pública) | o perfil passa a aparecer na busca (se tiver dia livre na agenda) |

O item 7 é o mais importante: é onde aparece se o EF Core está salvando direito a troca de especialidades (o `SetSkills` do passo 1).

### Antes de subir

```
dotnet test -c Release
dotnet format --verify-no-changes --exclude src/ChefExpress.Infrastructure/Persistence/Migrations
```

(Uso `-c Release` porque, com a API rodando pelo Rider, a pasta de Debug fica travada.)

## Depois deste passo

Com os testes passando, eu subo pra branch, atualizo o `CONTINUAR.md` e abro o PR da `marco/perfil-profissional` pra main.

## Decisões deste passo

Já decidido:

- Teste do controller fica pra uma tarefa futura de testes de integração.
- Comentários `/// <summary>` ficam no controller.
- Descrição passa a ser obrigatória.
- Teto do valor da hora continua R$ 10.000.
