# Tarefas 13 e 14: onde paramos

Resumo pra quem for continuar as tarefas 13 (rotas de conversa e proposta, com a taxa) e 14 (tela de negociação). Responsável: Marco.

## Situação em 03/12/2026

Prontas. O PR da `marco/conversa-e-proposta` pra main fica **esperando a revisão do Gabriel antes do merge**, porque as tarefas 15 a 17 dele dependem destas rotas e telas.

- Plano e decisões: `plano.md`.
- Parte 1, a taxa: `parte-1-taxa-e-dominio.md`.
- Parte 2, as rotas (tarefa 13): `parte-2-rotas.md`.
- Parte 3, as telas (tarefa 14): `parte-3-telas.md`.
- Backend: 215 testes passando (23 novos), `dotnet format` ok. Sem migration.
- Frontend: 67 testes passando (14 novos), Prettier ok, build de produção sem avisos.
- Testado de verdade com a API e o MariaDB: criação, pedido repetido, outro cliente no mesmo período, pedido alheio dando 404, conversa, proposta com a taxa de cada lado, recusa, nova proposta, aceite com `Pay` nas ações, e as taxas e a regra salvas no banco.

## Pro Gabriel (tarefas 15 a 17)

- **Pagamento (15):** criar a rota (por exemplo `POST /api/orders/{id}/pay`) no `OrdersController`, usando `order.CanPay(today)` e `order.ConfirmPayment(dia, today)`; depois cancelar os pedidos abertos que disputam o mesmo dia e período (`order.CompetesWith(outro)`). Na tela, o botão "Pagar" já está em `order-detail.html`, desligado, e só aparece quando `actions` traz `"Pay"`: é ligar o clique e tirar o `disabled`.
- **Realizado e concluir (16):** `MarkDelivered` (chef) e `Complete` (cliente) já vêm em `actions` quando o `Order` permite. Falta a rota e o botão, no mesmo padrão dos outros.
- **Avaliação (16 e 17):** depois de `Completed`.
- O jeito de cada ação no service é o `ChangeAsync` do `OrderService` (confere lado, data e status, muda e salva).

## O que ficou pra depois

- Conversa em tempo real (WebSocket); hoje a tela busca de novo a cada 15 segundos.
- Aviso de mensagem nova (contador no menu, e-mail).
- Os pedidos de teste criados no teste de verdade ficaram no banco de desenvolvimento (dois da Carla e um do Diego, com a Ana; a descrição começa com "Teste"). Servem pra ver as telas com dados.

## Combinados do grupo

- Plano num .md comentado antes do código, e esperar o ok.
- Nomes no código em inglês. Textos pro usuário em português natural, sem emojis nem travessões.
- Não apagar branches depois do merge (o professor vê o que cada um fez).
