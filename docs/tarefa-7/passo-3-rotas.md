# Tarefa 7, passo 3: as rotas da agenda (Api)

Base: branch `marco/agenda`, com o passo 1 (commit 4c7127c) e o passo 2 (commit 6dbd172) já feitos. 168 testes passando.

> **Atualizado com a reserva por período** ([`docs/reserva-por-periodo/plano.md`](../reserva-por-periodo/plano.md)): a reserva deixou de travar o dia inteiro e passou a travar só o período do pedido. O texto e o código abaixo já estão com a regra nova (`BookedPeriods` no lugar do `IsBooked`).

## O que já está pronto e só falta ligar

| Peça | Onde está |
|---|---|
| `IMyAgendaService` com `ListAsync`, `SetAsync` e `RemoveAsync` | Application, passo 2 (já registrado no `DependencyInjection`) |
| `AvailableDateResponse` e `SetAvailableDateRequest` | Application, passo 2 |
| `GetWithAgendaByUserIdAsync` no repositório | Infrastructure, passo 2 |
| `[Authorize(Roles = ...)]`, `User.GetUserId()` e `this.ToProblem(...)` | Os mesmos do `MyProfileController` da tarefa 6 |

Igual à tarefa 6: não precisa de migration nem de registrar nada novo.

## O que entra neste passo

1. Um arquivo novo: `backend/src/ChefExpress.Api/Controllers/MyAgendaController.cs`
2. Exemplos no `backend/src/ChefExpress.Api/ChefExpress.Api.http`
3. Teste de verdade no MariaDB

## 1. O controller

Arquivo: `backend/src/ChefExpress.Api/Controllers/MyAgendaController.cs`

```csharp
using ChefExpress.Api.Extensions;
using ChefExpress.Application.Abstractions.Authentication;
using ChefExpress.Application.Professionals.MyAgenda;
using ChefExpress.Domain.Users;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChefExpress.Api.Controllers;

// Mesmo jeito do MyProfileController: rota em "me", o id vem do token,
// e a classe inteira é só pra Profissional (sem token = 401, Cliente = 403).
[ApiController]
[Route("api/professionals/me/available-dates")]
[Produces("application/json")]
[Authorize(Roles = nameof(UserRole.Professional))]
public sealed class MyAgendaController(IMyAgendaService agenda) : ControllerBase
{
    /// <summary>Dias do Profissional logado, de hoje em diante, com os períodos. Os períodos reservados vêm em bookedPeriods.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AvailableDateResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        var result = await agenda.ListAsync(userId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error);
    }

    /// <summary>
    /// Coloca o dia na agenda com os períodos escolhidos, ou troca os períodos se o dia já estiver lá.
    /// A data vai na rota, no formato 2026-12-20.
    /// </summary>
    [HttpPut("{date}")]
    [ProducesResponseType<AvailableDateResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Set(DateOnly date, SetAvailableDateRequest request, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        var result = await agenda.SetAsync(userId, date, request, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error);
    }

    /// <summary>Tira o dia da agenda. Dia com período reservado não pode ser removido.</summary>
    [HttpDelete("{date}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Remove(DateOnly date, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        // O serviço devolve só o erro: null quer dizer que deu certo (passo 2).
        var error = await agenda.RemoveAsync(userId, date, cancellationToken);
        return error is null ? NoContent() : this.ToProblem(error);
    }
}
```

### Por que cada coisa está assim

- **Controller separado do `MyProfileController`.** Cada um usa um serviço e cuida de uma parte da tela. Os dois têm a mesma regra de acesso, então não tem nada pra misturar. As rotas não brigam: `/me` vai pro Meu Perfil e `/me/available-dates` vem pra cá.
- **`DateOnly date` direto na rota.** O ASP.NET já sabe ler `2026-12-20` como `DateOnly`. Não coloquei restrição na rota (tipo `{date:datetime}`), porque com ela uma data errada daria 404 ("rota não existe"), que confunde mais que o 400 que o ASP.NET devolve sem ela.
- **PUT devolve 200 com o dia salvo, tanto pra dia novo quanto pra dia alterado.** Daria pra devolver 201 só quando o dia é novo, mas aí o serviço teria que contar se criou ou alterou, e a tela trata os dois casos do mesmo jeito: pinta o dia no calendário com os períodos que voltaram.
- **DELETE devolve 204, sem corpo.** Não tem nada pra mostrar depois que o dia sai.
- **Quando dá 404 no GET e no PUT?** Só se um Profissional não tiver perfil, o que não deveria acontecer (o cadastro cria o perfil). No DELETE, 404 também é "esse dia não está na sua agenda".

## 2. Exemplos no `ChefExpress.Api.http`

No final do arquivo. Usa a Ana (`chef@chefexpress.dev`), a conta de teste principal do seeder do Gabriel, que já tem dias livres. A senha das contas de teste é `Senha123`, como está no README.

O dia dos exemplos fica numa variável com a data escrita. Pensei em calcular "hoje + 30 dias" com o `$datetime` do arquivo `.http`, mas esse formato é do cliente do Visual Studio e não tenho certeza de que o do Rider entende igual. A data escrita funciona nos dois; só precisa trocar quando passar.

```http
### Agenda: login da chef de teste (senha no README)
# @name loginChef
POST {{api}}/api/auth/login
Content-Type: application/json

{
  "email": "chef@chefexpress.dev",
  "password": "Senha123"
}

### Agenda: listar (de hoje em diante, períodos reservados em bookedPeriods)
GET {{api}}/api/professionals/me/available-dates
Authorization: Bearer {{loginChef.response.body.accessToken}}

# Dia usado nos exemplos abaixo: tem que ser de hoje até 6 meses pra frente (troque quando passar).
@agendaDay = 2027-01-10

### Agenda: colocar o dia ou trocar os períodos dele
PUT {{api}}/api/professionals/me/available-dates/{{agendaDay}}
Authorization: Bearer {{loginChef.response.body.accessToken}}
Content-Type: application/json

{
  "periods": ["Morning", "Evening"]
}

### Agenda: tirar o dia da agenda
DELETE {{api}}/api/professionals/me/available-dates/{{agendaDay}}
Authorization: Bearer {{loginChef.response.body.accessToken}}
```

## 3. Testes

### Automáticos

Nenhum novo neste passo, pelo mesmo motivo da tarefa 6: o controller não tem regra, e tudo que pode dar errado está nos testes do passo 1 (Domain) e do passo 2 (serviço). O teste do controller entra junto com a tarefa futura de testes de integração.

### Manual, no MariaDB

Com a API em desenvolvimento (o seeder cria as contas de teste). Roteiro, com o resultado esperado:

| # | O que fazer | Esperado |
|---|---|---|
| 1 | `GET` sem token | 401 |
| 2 | `GET` com token de Cliente (`cliente@chefexpress.dev`) | 403 |
| 3 | `GET` com a Ana | 200, dias de hoje em diante, em ordem, com os períodos |
| 4 | `GET` com o Tiago (`chef.sem-agenda`, só datas passadas) | 200, lista vazia |
| 5 | `PUT` daqui a 30 dias com `["Evening","Morning"]` | 200, `periods: ["Morning","Evening"]`; aparece no `GET` |
| 6 | `PUT` do mesmo dia com `["Afternoon"]` | 200, só tarde; no banco continua uma linha só pra esse dia |
| 7 | `PUT` de ontem, de hoje + 6 meses + 1 dia, e com `periods: []` | 400 com a mensagem certa em `date` ou `periods` |
| 8 | `PUT` tirando um período reservado e `DELETE` num dia reservado da Lúcia (`chef.ocupado`) | 409, "A manhã já está reservada..." e "Esse dia tem período reservado..." |
| 9 | `DELETE` do dia do item 5 | 204; a linha sumiu da tabela `available_dates` |
| 10 | `DELETE` do mesmo dia de novo | 404, "Esse dia não está na sua agenda." |
| 11 | Busca pública com `date` = dia do item 5 (antes do item 9) | a Ana aparece; depois do `DELETE`, não aparece mais |

O item 9 é o mais importante: é onde aparece se o EF Core apaga mesmo a linha quando o dia sai da lista (o "órfão" explicado no passo 1). O item 11 confere que a agenda conversa certo com a busca do Gabriel.

### Antes de subir

Dentro da pasta `backend`:

```
dotnet test -c Release
dotnet format --verify-no-changes --exclude src/ChefExpress.Infrastructure/Persistence/Migrations
```

## Depois deste passo

Com tudo passando, eu atualizo o README (tarefa 7 como feita, e as rotas da agenda na parte da API), escrevo o `CONTINUAR.md` da tarefa 7, subo a branch e abro o PR pra main.

## Decisões deste passo

- O PUT devolve 200 tanto pra dia novo quanto pra dia alterado.
- O README é atualizado junto com o PR.
