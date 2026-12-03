# Tarefa 6: onde paramos

Resumo pra quem for continuar a tarefa 6 (rotas de perfil e especialidades do chef). Responsável: Marco.

## Situação em 02/12/2026

Os três passos estão prontos. Falta só o PR da `marco/perfil-profissional` pra main ser revisado e entrar.

- Branch: `marco/perfil-profissional`. Começou a partir da `gabriel/search`; o PR #8 do Gabriel já entrou na main e a main foi juntada nesta branch, então o PR mostra só os commits da tarefa 6.
- Passo 1 (Domain) feito: `UpdateDetails`, `SetSkills` e `IsComplete` no `ProfessionalProfile`. Detalhes em `passo-1-regras-do-perfil.md`.
- Passo 2 (Application) feito: `MyProfileDtos`, `MyProfileValidator`, `MyProfileService`, `IProfessionalProfileRepository` e o `ProfessionalProfileRepository` na Infrastructure. Detalhes em `passo-2-caso-de-uso.md`.
- Passo 3 (Api) feito: `MyProfileController` com `GET` e `PUT /api/professionals/me`, só pra Profissional, e exemplos no `ChefExpress.Api.http`. Detalhes em `passo-3-rotas.md`.
- 145 testes passando, `dotnet format` ok.
- Testado de verdade no MariaDB: 401 sem token, 403 com Cliente, erros por campo em português, troca de especialidades gravando certo na `professional_skills`.

## Decisões do grupo

- A descrição do perfil é obrigatória.
- O teto do valor da hora continua R$ 10.000 (`ProfessionalProfile.BasePriceMax`). O campo é por hora; cobrar por evento seria outro campo e outra história.
- Os comentários `/// <summary>` ficam nos controllers, porque viram a descrição das rotas no Scalar.

## O que ficou pra depois

- Testes de integração da API (projeto com `WebApplicationFactory`), que testariam o controller de ponta a ponta. Hoje só existe o `ChefExpress.UnitTests`.
- Conferir no navegador que um perfil completo, com dias livres na agenda, aparece na busca pública.

## Combinados do grupo

- Ir passo a passo: antes de mexer no código, mostrar o passo num .md comentado em português e esperar o ok.
- Nomes no código em inglês. Textos e mensagens pro usuário em português natural, sem emojis nem travessões.
- Não apagar branches depois do merge (o professor vê o que cada um fez).
