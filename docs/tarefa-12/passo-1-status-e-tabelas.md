# Tarefa 12, passo 1: status do pedido e rascunho das tabelas

Tarefa 12 do backlog: "Tabelas de pedidos e mensagens (C# + MariaDB)". Responsável: Marco.

**Este arquivo também é pro Gabriel.** As tarefas 15 (pagamento simulado e reserva da data) e 16 (conclusão e avaliação) dependem dos status descritos aqui. O README pede pra combinar os status no começo da semana 3, e é isso que este arquivo propõe. Comentários e mudanças são bem-vindos antes de qualquer código.

> **Atualizado com a reserva por período** ([`docs/reserva-por-periodo/plano.md`](../reserva-por-periodo/plano.md)): o pagamento reserva só o período do pedido (manhã, tarde ou noite), e não mais o dia inteiro. O texto e o código abaixo já estão com a regra nova.

Base: main atualizada (commit 01b704e, com as tarefas 6, 7 e 8). Branch de trabalho: `marco/pedidos`.

## De onde vêm as regras

As histórias 5 a 8 do planejamento não estão no repositório. As regras abaixo vêm do README (backlog, "Ordem e combinados entre as partes" e a decisão da "Taxa de serviço") e do fluxo combinado:

- o pedido nasce aguardando proposta;
- o chef pode recusar sem mandar proposta;
- o chef manda proposta e o cliente aceita ou recusa; se recusar, o chef pode mandar outra;
- com o pagamento simulado, o pedido vira confirmado e o período do pedido é reservado (os outros períodos do dia continuam livres);
- o chef marca como realizado e o cliente confirma; aí vira concluído.

## 1. Os status do pedido

Nome no código (inglês), como aparece na tela (português), e quem leva o pedido até ele:

| Status | Na tela | Quem muda pra cá | Quando | Tarefa |
|---|---|---|---|---|
| `AwaitingProposal` | Aguardando proposta | Cliente | Cria o pedido, escolhendo um dia livre do chef | 12/13 |
| | | (automático) | O cliente recusa a proposta: o pedido volta pra cá, e o chef pode mandar outra | 13 |
| `ProposalSent` | Proposta enviada | Profissional | Envia uma proposta (horas, ingredientes, valor) | 13 |
| `AwaitingPayment` | Aguardando pagamento | Cliente | Aceita a proposta | 13 |
| `Confirmed` | Confirmado | Cliente | Faz o pagamento simulado. **O período do pedido é reservado** (`AvailableDate.Book(período)`); o resto do dia continua livre | 15 |
| `Delivered` | Realizado, aguardando o cliente | Profissional | Marca que fez o serviço (só a partir do dia do pedido) | 16 |
| `Completed` | Concluído | Cliente | Confirma que o serviço foi feito. A partir daqui pode avaliar | 16 |
| `Declined` | Recusado pelo profissional | Profissional | Recusa o pedido, com ou sem proposta enviada antes | 13 |
| `Cancelled` | Cancelado | Cliente | Desiste antes de pagar | 13 |
| | | (automático) | Outro cliente pagou primeiro pelo mesmo dia **e período** do mesmo chef | 15 |

`Completed`, `Declined` e `Cancelled` são finais: dali o pedido não sai mais.

### O caminho, em desenho

```
                       cliente recusa a proposta
                    +----------------------------+
                    v                            |
  [cria] --> AwaitingProposal --(chef envia)--> ProposalSent --(cliente aceita)--> AwaitingPayment
                 |                                |                                      |
                 | chef recusa                    | chef recusa                          | cliente paga (tarefa 15)
                 v                                v                                      v
              Declined                         Declined                              Confirmed
                                                                                         |
  Cancelled <-- cliente desiste (AwaitingProposal, ProposalSent ou AwaitingPayment)      | chef marca realizado (tarefa 16)
  Cancelled <-- outro cliente pagou o mesmo dia e período (tarefa 15)                    v
                                                                                     Delivered
                                                                                         |
                                                                                         | cliente confirma (tarefa 16)
                                                                                         v
                                                                                     Completed
```

### Por que cada escolha

- **Recusar a proposta volta pra `AwaitingProposal`, em vez de criar um status "Proposta recusada".** Do ponto de vista do pedido, a situação é a mesma de antes: falta uma proposta que o cliente aceite. A proposta recusada continua guardada, com o status dela (ver tabela `order_proposals`), então o histórico não se perde.
- **`AwaitingPayment` separado de `Confirmed`.** Aceitar (tarefa 13, Marco) e pagar (tarefa 15, Gabriel) ficam em passos diferentes. Cada um pode testar a sua parte sem depender do outro, e a tela mostra "Aguardando pagamento" com o botão de pagar.
- **O período só é reservado no pagamento, não no aceite.** É o que o planejamento diz ("com o pagamento simulado vira confirmado e a data é reservada"). Até pagar, o período continua livre na busca e outro cliente pode pedir o mesmo dia e período.
- **Dois clientes no mesmo dia e período: quem paga primeiro leva.** A agenda reserva **só o período do pedido** (`BookedPeriods`, por período). Quando um pagamento reserva a manhã do dia 10, os outros pedidos abertos daquele chef **na manhã do dia 10** viram `Cancelled` automaticamente, e o cliente vê o motivo. Pedidos pra tarde ou pra noite do mesmo dia continuam abertos. O `Order.CompetesWith(outro)` diz se dois pedidos disputam o mesmo dia e período. A conta de teste `cliente2@chefexpress.dev` já existe pra testar isso.
- **`Delivered` antes de `Completed`.** O chef diz que fez; o cliente confirma. Assim a avaliação (tarefa 16) só abre depois que os dois concordam que o serviço aconteceu.
- **`Declined` separado de `Cancelled`.** Mostra pro cliente quem encerrou o pedido: "o profissional recusou" é diferente de "você cancelou".

### O que cada um pode fazer em cada status

| Status | Cliente pode | Profissional pode | Mensagens |
|---|---|---|---|
| `AwaitingProposal` | cancelar | enviar proposta, recusar | sim |
| `ProposalSent` | aceitar, recusar a proposta, cancelar | recusar o pedido | sim |
| `AwaitingPayment` | pagar, cancelar | (espera) | sim |
| `Confirmed` | (espera o dia) | marcar realizado (a partir do dia do pedido) | sim |
| `Delivered` | confirmar | (espera) | sim |
| `Completed` | avaliar (tarefa 16) | (nada) | não, só leitura |
| `Declined` / `Cancelled` | (nada) | (nada) | não, só leitura |

Essa regra fica num lugar só, no Domain (`Order`), em métodos como `SendProposal`, `Accept`, `Pay`, `MarkDelivered`, `Complete`, `Decline` e `Cancel`. Cada um confere se o status atual permite a mudança. Assim as tarefas 13, 15 e 16 só chamam o método, sem repetir a regra.

## 2. Rascunho das tabelas

Seguindo as convenções do projeto: id `Guid` gerado no código, datas e horas em UTC, dia do pedido como `date`, enums guardados como texto (igual ao `Role` do usuário, fica legível no banco), dinheiro como `decimal(10,2)` (igual ao `BasePrice`).

### `orders` (o pedido)

| Coluna | Tipo | Observação |
|---|---|---|
| `Id` | char(36) | |
| `ClientId` | char(36) | FK `users`. Quem pediu |
| `ProfessionalProfileId` | char(36) | FK `professional_profiles`. Igual à agenda, que também liga pelo perfil |
| `Date` | date | Tem que ser um dia da agenda do chef, de hoje em diante |
| `Period` | varchar(20) | `Morning`, `Afternoon` ou `Evening`. Tem que ser um período livre (oferecido e não reservado) naquele dia |
| `ServiceType` | varchar(20) | `WeeklyMeals` (marmitas da semana) ou `Event` (festa ou evento) |
| `ServiceMode` | varchar(20) | `CookOnly` (o chef só cozinha, cliente fornece ingredientes e utensílios) ou `FullService` (o chef leva ingredientes e utensílios) |
| `GuestCount` | int | Quantas pessoas. Obrigatório, de 1 a 500 (o teto é só pra pegar erro de digitação) |
| `Description` | varchar(2000) | Texto livre do cliente: o que quer, restrições, detalhes |
| `Status` | varchar(20) | Os status da seção 1 |
| `CloseReason` | varchar(500), opcional | Motivo de `Declined` ou `Cancelled` (ex.: "Outro cliente reservou esse período.") |
| `CreatedAt` | datetime(6) | |
| `UpdatedAt` | datetime(6) | Última mudança (status ou mensagem nova) |

Índices: `(ClientId, CreatedAt)` pra lista "meus pedidos" do cliente; `(ProfessionalProfileId, Date)` pra lista do chef e pra achar os outros pedidos do mesmo dia e período na tarefa 15; `Status`.

Exclusão: `Restrict` nas duas FKs. Pedido é histórico (e a avaliação depende dele), então não some se alguém mexer no usuário ou no perfil.

### `order_messages` (as mensagens do pedido)

| Coluna | Tipo | Observação |
|---|---|---|
| `Id` | char(36) | |
| `OrderId` | char(36) | FK `orders` (Cascade: a mensagem só existe dentro do pedido) |
| `AuthorId` | char(36) | FK `users`. Só o cliente e o chef do pedido escrevem |
| `Text` | varchar(2000) | |
| `SentAt` | datetime(6) | Data e hora, em UTC |

Índice: `(OrderId, SentAt)`, pra carregar a conversa em ordem.

### `order_proposals` (a proposta, preenchida na tarefa 13)

Fica em tabela própria, e não em colunas do `orders`, porque um pedido pode ter **várias propostas** (o cliente recusa e o chef manda outra). Cada uma guarda os valores do momento em que foi enviada.

| Coluna | Tipo | Observação |
|---|---|---|
| `Id` | char(36) | |
| `OrderId` | char(36) | FK `orders` (Cascade) |
| `Hours` | decimal(4,1) | Horas de trabalho (ex.: 4,5) |
| `Ingredients` | varchar(2000) | O que está incluído (ingredientes e utensílios, quando o chef leva) |
| `ServicePrice` | decimal(10,2) | Valor do serviço, decidido pelo chef |
| `ClientFee` | decimal(10,2) | Taxa do cliente calculada no envio |
| `ProfessionalFee` | decimal(10,2) | Taxa do profissional calculada no envio |
| `ClientFeePercent`, `ClientFeeMinimum` | decimal | A regra usada no cálculo, copiada da configuração no envio |
| `ProfessionalFeePercent`, `ProfessionalFeeMinimum` | decimal | Idem |
| `Status` | varchar(20) | `Pending`, `Accepted` ou `Rejected` |
| `SentAt` | datetime(6) | |
| `RespondedAt` | datetime(6), opcional | Quando o cliente aceitou ou recusou |

Por que guardar as taxas **e** a regra? É a decisão da "Taxa de serviço" no README: se a configuração mudar depois, a proposta já enviada continua com os mesmos valores, e dá pra explicar de onde veio cada número. O total do cliente (`ServicePrice + ClientFee`) e o que o chef recebe (`ServicePrice - ProfessionalFee`) são contas simples e não precisam de coluna.

Regra: só uma proposta `Pending` por pedido. Enviar uma nova só é possível em `AwaitingProposal`.

**O que a tarefa 12 cria e o que fica pra 13:** a tabela `order_proposals` e a classe `OrderProposal` entram já na migration desta tarefa, pra não precisar de outra migration logo em seguida. O cálculo da taxa (`max(mínimo, percentual × valor)`) e as rotas ficam na tarefa 13.

### Fora desta tarefa

- **Pagamento (tarefa 15, Gabriel):** o pagamento é simulado, então a proposta sugere não criar tabela de pagamentos: `ConfirmPayment()` no pedido muda pra `Confirmed` e reserva o período; o service cancela os outros pedidos do mesmo dia e período (`CompetesWith`). Se o Gabriel quiser guardar um registro do pagamento (data, valor pago), é uma tabela dele, ligada ao `orders`.
- **Avaliação (tarefa 16, Gabriel):** tabela `reviews` dele, uma por pedido `Completed`. A nota média do perfil vem dali.

## 3. Decisões

1. **Cancelar depois de pagar fica fora do MVP.** O cliente só cancela antes de pagar.
2. **Pedido que passou da data sem fechar é tratado como encerrado**, sem status novo. Um pedido em `AwaitingProposal`, `ProposalSent` ou `AwaitingPayment` com a data já passada não aceita mais proposta, aceite nem pagamento; a tela mostra "a data já passou". Cancelar e recusar continuam permitidos, pra limpar a lista.
3. **Número de pessoas vira campo próprio e obrigatório** (`GuestCount`, na tabela `orders`). Quem preenche é o cliente, ao criar o pedido, e o chef vê antes de mandar a proposta.
4. **Sem mensagens automáticas na conversa.** A tela da tarefa 14 monta a linha do tempo juntando mensagens, propostas e mudanças de status.

## Próximos passos (depois do ok)

2. **Domain:** as classes `Order`, `OrderMessage` e `OrderProposal`, os enums, e os métodos que mudam o status com as regras da seção 1. Com testes de cada mudança permitida e proibida.
3. **Infrastructure:** as configurações do EF Core e a migration `AddOrders`, criada com `dotnet ef`.

As rotas de criar o pedido, conversar e propor ficam na tarefa 13, como está no backlog.
