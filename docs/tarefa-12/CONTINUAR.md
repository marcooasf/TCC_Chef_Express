# Tarefa 12: onde paramos

Resumo pra quem for continuar a tarefa 12 (tabelas de pedidos e mensagens). Responsável: Marco.

## Situação em 03/12/2026

Os três passos estão prontos.

- Branch: `marco/pedidos`, criada a partir da main já com a tarefa 8 (PR #11).
- Passo 1: status do pedido, quem muda cada um, e o rascunho das tabelas. **É a referência pro Gabriel nas tarefas 15 e 16.** Detalhes em `passo-1-status-e-tabelas.md`.
- Passo 2 (Domain): `Order`, `OrderProposal`, `OrderMessage`, os enums e os métodos de cada mudança de status, com as versões `Can...`. Detalhes em `passo-2-dominio-do-pedido.md`.
- Passo 3 (Infrastructure): configurações do EF Core e a migration `AddOrders`, aplicada e testada no MariaDB. Detalhes em `passo-3-tabelas-e-migration.md`.
- 186 testes passando, `dotnet format` ok.

## Decisões do grupo

- Cancelar depois de pagar fica fora do MVP.
- Pedido com a data passada e ainda aberto é tratado como encerrado (`IsExpired`), sem status novo.
- Número de pessoas é campo próprio e obrigatório (1 a 500).
- Sem mensagens automáticas na conversa: a tela da tarefa 14 monta a linha do tempo.
- A proposta tem o status `Closed` pra quando o pedido é recusado ou cancelado com ela em aberto.
- Horas da proposta de 0,5 a 24, em meias horas.
- Excluir conta fica fora do MVP; quando entrar, cancela os pedidos em aberto do usuário em vez de apagar.
- Percentual da taxa guardado como fração (0,05 = 5%).

## Pro Gabriel (tarefas 15 e 16)

- **Pagamento (15):** `order.CanPay(today)` e depois `order.ConfirmPayment(dia, today)`, que reserva **só o período do pedido** (`AvailableDate.Book(order.Period)`; reserva por período, veja `docs/reserva-por-periodo/plano.md`). Depois, cancelar os outros pedidos abertos que disputam o mesmo dia e período (`order.CompetesWith(outro)`) com `outro.Cancel("Outro cliente reservou esse período.")`. Pedidos pra outros períodos do mesmo dia continuam abertos. O índice `(ProfessionalProfileId, Date)` existe pra essa busca.
- **Conclusão (16):** `CanMarkDelivered(today)` e `MarkDelivered(today)` pro chef (a partir do dia do pedido); `CanComplete` e `Complete()` pro cliente. A avaliação só depois de `Completed`.
- O "hoje" é sempre o `clock.Today()` (horário de Brasília), como na busca.

## Próxima tarefa (13, Marco)

Rotas de criar o pedido, listar, conversar, enviar, aceitar e recusar proposta, recusar e cancelar o pedido; e o cálculo da taxa (`max(mínimo, percentual × valor)`) com os 4 números na configuração.

## Combinados do grupo

- Ir passo a passo: antes de mexer no código, mostrar o passo num .md comentado em português e esperar o ok.
- Nomes no código em inglês. Textos e mensagens pro usuário em português natural, sem emojis nem travessões.
- Não apagar branches depois do merge (o professor vê o que cada um fez).
