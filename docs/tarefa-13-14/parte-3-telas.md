# Tarefas 13 e 14, parte 3: as telas (tarefa 14)

Decisões que valem pra esta parte (do `plano.md`): os botões vêm de `actions` (a API calcula); cada lado vê só a própria taxa; a conversa atualiza a cada 15 segundos, sem WebSocket.

## Arquivos

No estilo do Gabriel: o que conversa com a API em `core/`, as telas em `features/`.

| Arquivo | O que tem |
|---|---|
| `core/orders/orders.models.ts` | O formato dos dados (igual às respostas da parte 2) |
| `core/orders/orders.api.ts` | `OrdersApi`: uma função por rota |
| `core/orders/order-labels.ts` | Nomes em português dos status, tipos e modalidades (como o `day-periods.ts` do Gabriel), a regra das abas e a prévia da taxa |
| `features/orders/status-chip/` | O selo do status (texto, ícone e cor) |
| `features/orders/new-order/` | Novo pedido |
| `features/orders/my-orders/` | Meus pedidos |
| `features/orders/order-detail/` | A tela do pedido |
| `app.routes.ts` | `pedidos/novo` e `pedidos` saem da página provisória; entra `pedidos/:id` |

Reaproveitado: `ProfessionalsApi.getById` (perfil público, com os períodos livres de cada dia), `DAY_PERIODS`, `Avatar`, `MoneyInput`, `toApiError`, `applyServerErrors`, `fieldMessage`, `parseDateOnly`.

## Nomes e cores dos status

```ts
export const ORDER_STATUS: Record<OrderStatus, StatusLabel> = {
  AwaitingProposal: { label: 'Aguardando proposta', icon: 'hourglass_top', tone: 'waiting' },
  ProposalSent: { label: 'Proposta enviada', icon: 'request_quote', tone: 'waiting' },
  AwaitingPayment: { label: 'Aguardando pagamento', icon: 'payments', tone: 'waiting' },
  Confirmed: { label: 'Confirmado', icon: 'event_available', tone: 'confirmed' },
  Delivered: { label: 'Realizado, aguardando o cliente', icon: 'task_alt', tone: 'confirmed' },
  Completed: { label: 'Concluído', icon: 'verified', tone: 'done' },
  Declined: { label: 'Recusado pelo profissional', icon: 'block', tone: 'closed' },
  Cancelled: { label: 'Cancelado', icon: 'cancel', tone: 'closed' },
};

// Pedido aberto com a data passada (decisão da tarefa 12): aparece como encerrado.
export const EXPIRED_STATUS: StatusLabel = { label: 'A data já passou', icon: 'event_busy', tone: 'closed' };
```

O selo sempre mostra texto e ícone, nunca só a cor.

## Novo pedido (`/pedidos/novo?profissional=<id>&data=<yyyy-MM-dd>`)

- Aberto pelo botão "Solicitar para <dia>" do perfil público do Gabriel, que já mandava o profissional e a data.
- Mostra o chef (foto, cidade, preço por hora) e o dia escolhido.
- **Só os períodos livres daquele dia** aparecem. Com a reserva por período, se a manhã já estiver paga, só tarde e noite aparecem. Com um só período livre, ele já vem escolhido.
- Tipo de serviço, modalidade (com uma explicação curta de cada uma), número de pessoas e descrição, com o erro embaixo de cada campo.
- Se o dia não estiver mais livre: "Esse dia não está mais livre com esse profissional. Escolha outro dia." e o botão de voltar pro perfil.
- Enviou, abre direto a tela do pedido. Erro da API (período ocupado, pedido repetido) aparece em cima do formulário.

## Meus pedidos (`/pedidos`)

- Duas abas: **Em andamento** e **Encerrados** (concluídos, recusados, cancelados e os que passaram da data), com a quantidade em cada uma.
- Cada pedido: a outra pessoa (foto e nome), dia, período, tipo, pessoas, o selo do status e a última atualização. Clicou, abre o pedido.
- Vazio: o cliente vê "Buscar profissionais"; o chef vê o link pro Meu Perfil e agenda.

## Tela do pedido (`/pedidos/:id`)

- **Topo:** a outra pessoa, o selo do status, dia e período, tipo, modalidade e pessoas. Aviso se a data passou; motivo, se foi recusado ou cancelado.
- **Pedido:** a descrição do cliente.
- **Conversa:** as minhas mensagens de um lado, as da outra pessoa do outro, com nome e hora. Enter envia (Shift+Enter quebra linha). Pedido encerrado: só leitura.
- **Proposta:** a atual (ou a aceita) com horas, o que está incluído e os valores **do meu lado**:
  - cliente: valor do serviço, taxa de serviço e **total a pagar**;
  - chef: valor do serviço, taxa da plataforma e **você recebe**.
  As recusadas ficam em "Propostas anteriores", fechado.
- **Formulário de proposta** (chef, quando `SendProposal` vem nas ações), com a prévia enquanto digita:

```ts
/** Same rule as the API (ServiceFeeRule): max(minimum, percent x price). Preview only. */
export function feeFor(price: number, fee: ServiceFee): number {
  return Math.max(fee.minimum, Math.round(price * fee.percent * 100) / 100);
}
```

  "Taxa da plataforma R$ 6,00 · você recebe R$ 114,00". A prévia usa os números do lado do chef (`GET /api/orders/service-fee`), mas quem calcula de verdade, e salva, é a API.
- **Botões:** só os que vêm em `actions`:

```html
@if (can('AcceptProposal')) { <button>Aceitar proposta</button> }
@if (can('RejectProposal')) { <button>Recusar proposta</button> }
@if (can('Pay')) {
  <!-- Task 15 (Gabriel): turn this button on and call the payment route. -->
  <button mat-flat-button class="pay" disabled>Pagar R$ 420,00</button>
  <p>O pagamento chega na próxima etapa.</p>
}
```

  Recusar e cancelar pedem confirmação, com o motivo opcional, e avisam que não dá pra desfazer.
- **Atualização:** pedido e conversa são buscados de novo a cada 15 segundos (e quando a aba volta a ficar visível). Uma ação que dá 409 (o pedido mudou enquanto a tela estava aberta) também recarrega.

## Pro Gabriel (tarefas 15 a 17)

- **Pagar:** o botão já está em `order-detail.html`, desligado, e só aparece quando `actions` traz `"Pay"`. É ligar o `(click)` na rota de pagamento e tirar o `disabled`. O valor mostrado é o `clientTotal` da proposta aceita.
- **Realizado e concluir:** `MarkDelivered` (chef) e `Complete` (cliente) já vêm em `actions` quando o `Order` permite. Os botões ainda não existem; o padrão é o mesmo dos outros (`@if (can('MarkDelivered'))`).
- **Status novos na tela:** os nomes já estão todos em `order-labels.ts`.

## Testes (14 novos, 67 no total)

| Arquivo | O que confere |
|---|---|
| `orders.api.spec.ts` | Criar com POST e cada ação na rota certa, com o corpo certo |
| `order-labels.spec.ts` | Prévia da taxa igual à da API; abas (vencido vai pra Encerrados) |
| `new-order.spec.ts` | Só os períodos livres; dia ocupado; envio com o corpo certo e abertura do pedido; erro 409 da API na tela |
| `my-orders.spec.ts` | Abas; lista vazia do cliente |
| `order-detail.spec.ts` | Cliente vê só a própria taxa e os botões dele; aceitar leva a "Aguardando pagamento" com o botão de pagar desligado; chef vê a prévia "você recebe" e envia a proposta; enviar mensagem; encerrado fica só leitura; pedido de outra pessoa mostra "Pedido não encontrado" |

Um teste pegou um bug antes do commit: o formulário da conversa usava `(ngSubmit)` sem diretiva de formulário, então "Enviar" não fazia nada (e o navegador tentaria enviar a página). Trocado por `(submit)`.
