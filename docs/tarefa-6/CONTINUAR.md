# Tarefa 6: onde paramos

Resumo pra quem for continuar a tarefa 6 (rotas de perfil e especialidades do chef). Responsável: Marco.

## Situação em 02/12/2026

- Branch: `marco/perfil-profissional`. Começou a partir da `gabriel/search`; o PR #8 do Gabriel já entrou na main e a main foi juntada nesta branch, então o PR desta pode ser aberto pra main quando o passo 3 ficar pronto.
- Passo 1 (Domain) feito: `UpdateDetails`, `SetSkills` e `IsComplete` no `ProfessionalProfile`. Detalhes em `passo-1-regras-do-perfil.md`.
- Passo 2 (Application) feito: `MyProfileDtos`, `MyProfileValidator`, `MyProfileService`, `IProfessionalProfileRepository` e o `ProfessionalProfileRepository` na Infrastructure. Detalhes em `passo-2-caso-de-uso.md`.
- 144 testes passando, `dotnet format` ok.

## O que falta: passo 3 (Api)

Criar `backend/src/ChefExpress.Api/Controllers/MyProfileController.cs`:

- Rota base `api/professionals/me`
- `[Authorize(Roles = nameof(UserRole.Professional))]` na classe (sem token = 401, Cliente = 403)
- `GET` devolve `MyProfileResponse` (200) ou 404
- `PUT` recebe `UpdateMyProfileRequest` e devolve `MyProfileResponse` (200), 400 com erros por campo, ou 404
- Pegar o usuário com `User.GetUserId()` (se null, `Unauthorized()`)
- Converter erros com `this.ToProblem(result.Error)`, igual ao `AuthController`
- Não criar rota de especialidades: o `GET /api/skills` já existe (`SkillsController`, do Gabriel)

Também:

- Adicionar exemplos de GET e PUT no `ChefExpress.Api.http`
- Testar de verdade no MariaDB pelo Scalar (`/scalar`), principalmente trocar as especialidades e salvar de novo
- Rodar `dotnet test` e `dotnet format --verify-no-changes --exclude src/ChefExpress.Infrastructure/Persistence/Migrations`

## Combinados do grupo

- Ir passo a passo: antes de mexer no código, mostrar o passo num .md comentado em português e esperar o ok.
- Nomes no código em inglês. Textos e mensagens pro usuário em português natural, sem emojis nem travessões.
- Não apagar branches depois do merge (o professor vê o que cada um fez).

## Perguntas ainda abertas

1. O teto de R$ 10.000 por hora (`ProfessionalProfile.BasePriceMax`) está bom?
2. A descrição do perfil deve ser obrigatória? Hoje é opcional.
