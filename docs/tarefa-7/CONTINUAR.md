# Tarefa 7: onde paramos

Resumo pra quem for continuar a tarefa 7 (rotas da agenda de datas livres). Responsável: Marco.

## Situação em 03/12/2026

Os três passos estão prontos. Falta só o PR da `marco/agenda` pra main ser revisado e entrar.

- Branch: `marco/agenda`, criada a partir da main já com a tarefa 6 (PR #9).
- Passo 1 (Domain) feito: `SetAvailableDate`, `RemoveAvailableDate` e `FindAvailableDate` no `ProfessionalProfile`, com a trava de período reservado (reserva por período, veja `docs/reserva-por-periodo/plano.md`). Detalhes em `passo-1-regras-da-agenda.md`.
- Passo 2 (Application e Infrastructure) feito: `MyAgendaDtos`, `MyAgendaValidator`, `MyAgendaService`, `AgendaErrors` e `GetWithAgendaByUserIdAsync` no repositório. Detalhes em `passo-2-caso-de-uso.md`.
- Passo 3 (Api) feito: `MyAgendaController` com `GET`, `PUT /{date}` e `DELETE /{date}` em `/api/professionals/me/available-dates`, exemplos no `ChefExpress.Api.http` e README atualizado. Detalhes em `passo-3-rotas.md`.
- 168 testes passando, `dotnet format` ok.
- Testado de verdade no MariaDB com as contas de teste: 401, 403, lista vazia do Tiago, dia novo e troca de períodos (uma linha só no banco), datas fora do prazo, 409 nos dias reservados da Lúcia (na época, a reserva era do dia inteiro), `DELETE` apagando a linha, e a busca pública mostrando e deixando de mostrar a Ana no dia certo.

## Decisões do grupo

- Data na rota, um PUT pra adicionar e alterar, períodos como lista (`["Morning","Evening"]`).
- A agenda abre de hoje até 6 meses à frente, no horário de Brasília. Hoje conta.
- O PUT devolve 200 tanto pra dia novo quanto pra dia alterado.
- Uma data por vez.

## O que ficou pra depois

- Marcar vários dias de uma vez (por exemplo, "todos os sábados de janeiro"), quando a tela da tarefa 8 precisar.
- Testes de integração da API, que testariam os controllers de ponta a ponta (vale pra tarefa 6 também).
- Data em formato errado na rota ou período escrito errado (`"Noite"`) recebem o 400 padrão do ASP.NET, em inglês. A tela não manda isso, mas dá pra traduzir pra API inteira numa tarefa separada.
- Quando a tarefa 15 (pagamento e reserva) chegar, ela usa o `Order.ConfirmPayment`, que chama o `Book(período)` do `AvailableDate`. A reserva é por período: o período reservado fica travado pelas rotas da agenda, e o resto do dia continua livre.

## Combinados do grupo

- Ir passo a passo: antes de mexer no código, mostrar o passo num .md comentado em português e esperar o ok.
- Nomes no código em inglês. Textos e mensagens pro usuário em português natural, sem emojis nem travessões.
- Não apagar branches depois do merge (o professor vê o que cada um fez).
