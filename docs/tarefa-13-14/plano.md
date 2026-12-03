# Tarefas 13 e 14: conversa e proposta (C#) e tela de negociação (Angular)

Plano único das duas tarefas. Depois do ok, faço tudo seguido e registro cada parte num .md nesta pasta, como nas outras tarefas.

Base: main atualizada (commit 626ad27, com a tarefa 12 e a reserva por período). Branch: `marco/conversa-e-proposta`.

**O PR vai pra revisão do Gabriel antes do merge**, porque as tarefas 15 a 17 dele dependem destas rotas e telas.

## O que já existe

| Peça | Onde |
|---|---|
| Pedido, proposta, mensagem, status e as regras de cada mudança (`Order.Create`, `SendProposal`, `AcceptProposal`, `RejectProposal`, `Decline`, `Cancel`, `AddMessage`, `Can...`, `IsExpired`, `IsParticipant`) | Domain, tarefa 12 |
| Reserva por período: o pedido só nasce num período livre (`Order.IsFree`) | Domain, reserva por período |
| Tabelas `orders`, `order_messages` e `order_proposals` | Migration `AddOrders` |
| `User.GetUserId()`, `this.ToProblem(...)`, erros por campo em português | Autenticação e tarefas 6 e 7 |
| Rotas provisórias `pedidos/novo` (só Cliente, com `?profissional=<id>&data=<yyyy-MM-dd>`) e `pedidos` (logado) | `app.routes.ts` |
| Botão "Solicitar para <dia>" no perfil público, que abre `pedidos/novo` com o profissional e a data | Tela do Gabriel (tarefa 11) |
| Link "Meus pedidos" no topo, pra Cliente e Profissional | `header.ts` |

Não precisa de migration: as tabelas da tarefa 12 já têm tudo.

## 1. A taxa

Decisão do README: cada lado paga `máximo(mínimo, percentual × valor do serviço)`. O cliente paga a parte dele por cima; o profissional tem a parte dele descontada.

**Onde fica a regra:** no Domain, num `ServiceFeeRule` com os 4 números e um `Calculate(valor)` que devolve o `ProposalFees` da tarefa 12 (as duas taxas e a regra usada). A Infrastructure só lê os números do `appsettings` e registra a regra pronta. Assim a Application não precisa de pacote novo pra ler configuração, e a conta fica num lugar só, testável sem nada em volta.

```json
"ServiceFee": {
  "ClientPercent": 0.05,
  "ClientMinimum": 10.00,
  "ProfessionalPercent": 0.05,
  "ProfessionalMinimum": 5.00
}
```

```csharp
public sealed record ServiceFeeRule(decimal ClientPercent, decimal ClientMinimum, decimal ProfessionalPercent, decimal ProfessionalMinimum)
{
    // Centavos arredondados "pra cima no meio" (0,005 vira 0,01), como nas contas do dia a dia.
    public ProposalFees Calculate(decimal servicePrice) => new(
        Fee(servicePrice, ClientPercent, ClientMinimum),
        Fee(servicePrice, ProfessionalPercent, ProfessionalMinimum),
        ClientPercent, ClientMinimum, ProfessionalPercent, ProfessionalMinimum);

    private static decimal Fee(decimal price, decimal percent, decimal minimum) =>
        Math.Max(minimum, Math.Round(price * percent, 2, MidpointRounding.AwayFromZero));
}
```

Conferindo com a tabela do README: marmitas de R$ 120 dão R$ 10 pro cliente (5% seria R$ 6, vale o mínimo) e R$ 6 pro chef; jantar de R$ 400 dá R$ 20 e R$ 20; casamento de R$ 8.000 dá R$ 400 e R$ 400. Esses três viram teste.

Se a configuração vier com número inválido (percentual fora de 0 a 1, mínimo negativo), a API não sobe, com uma mensagem clara, igual ao que o Gabriel fez com a chave do JWT.

## 2. Rotas (tarefa 13)

Um controller novo, `OrdersController`, em `api/orders`, com `[Authorize]`. O usuário sempre vem do token. **Pedido de outra pessoa responde 404**, e não 403: assim ninguém descobre se um pedido existe só tentando ids.

| Rota | Quem | O que faz | Respostas |
|---|---|---|---|
| `POST /api/orders` | Cliente | Cria o pedido | 201 com o pedido, 400, 404 (profissional), 409 (período não está livre, ou pedido igual já aberto) |
| `GET /api/orders` | Os dois | Lista os pedidos do usuário (como cliente ou como chef), com novidade mais recente primeiro | 200 |
| `GET /api/orders/{id}` | Os dois do pedido | Abre o pedido: dados, propostas e as ações permitidas | 200, 404 |
| `GET /api/orders/{id}/messages` | Os dois do pedido | Conversa, em ordem | 200, 404 |
| `POST /api/orders/{id}/messages` | Os dois do pedido | Envia mensagem | 201, 400, 404, 409 (pedido encerrado) |
| `POST /api/orders/{id}/proposals` | Profissional do pedido | Envia proposta: horas, ingredientes, valor do serviço. Calcula e salva as taxas e a regra | 201 com o pedido, 400, 404, 409 |
| `POST /api/orders/{id}/proposal/accept` | Cliente do pedido | Aceita a proposta em aberto | 200, 404, 409 |
| `POST /api/orders/{id}/proposal/reject` | Cliente do pedido | Recusa a proposta; o chef pode mandar outra | 200, 404, 409 |
| `POST /api/orders/{id}/decline` | Profissional do pedido | Recusa o pedido, com motivo opcional | 200, 400, 404, 409 |
| `POST /api/orders/{id}/cancel` | Cliente do pedido | Cancela antes de pagar, com motivo opcional | 200, 400, 404, 409 |
| `GET /api/orders/service-fee` | Os dois | Os 4 números da taxa, pra tela mostrar a prévia enquanto o chef digita | 200 |

**Sem rota de pagar** (tarefa 15 do Gabriel). Mas a resposta do pedido já diz quando o cliente pode pagar (ver "ações" abaixo), então a tela e a rota dele só se encaixam.

### Corpo do pedido novo

```json
{
  "professionalId": "<id do perfil, o mesmo do perfil público>",
  "date": "2026-12-10",
  "period": "Evening",
  "serviceType": "Event",
  "serviceMode": "FullService",
  "guestCount": 20,
  "description": "Jantar de aniversário, sem lactose."
}
```

### O pedido aberto (`GET /api/orders/{id}`)

```json
{
  "id": "...",
  "status": "ProposalSent",
  "isExpired": false,
  "date": "2026-12-10", "period": "Evening",
  "serviceType": "Event", "serviceMode": "FullService",
  "guestCount": 20, "description": "...", "closeReason": null,
  "client": { "id": "...", "name": "Carla Mendes" },
  "professional": { "id": "<perfil>", "userId": "...", "name": "Ana Souza", "photoUrl": "/images/chefs/ana-souza.jpg" },
  "proposals": [
    { "id": "...", "hours": 4.0, "ingredients": "...", "servicePrice": 400.00,
      "clientFee": 20.00, "clientTotal": 420.00, "professionalFee": 20.00, "professionalNet": 380.00,
      "status": "Pending", "sentAt": "...", "respondedAt": null }
  ],
  "actions": ["AcceptProposal", "RejectProposal", "Cancel", "SendMessage"],
  "createdAt": "...", "updatedAt": "..."
}
```

**`actions`** é a lista do que **quem está logado** pode fazer agora, calculada com os `Can...` do `Order` e o papel da pessoa no pedido. Exemplos: o chef num pedido `AwaitingProposal` recebe `["SendProposal", "Decline", "SendMessage"]`; o cliente num `AwaitingPayment` recebe `["Pay", "Cancel", "SendMessage"]`. A tela só mostra os botões que estão na lista, sem repetir as regras do pedido no Angular. A tarefa 15 do Gabriel usa o `"Pay"` que já vem pronto.

### Erros

- **400 por campo**, em português, como nas outras rotas: período, tipo, modalidade, número de pessoas (1 a 500), descrição (obrigatória, até 2000), data (de hoje até 6 meses à frente, a mesma janela da agenda); horas (0,5 a 24, em meias horas), ingredientes (obrigatório, até 2000), valor do serviço; texto da mensagem (obrigatório, até 2000); motivo (até 500).
- **409 com mensagem**: "Esse período não está mais livre. Escolha outro.", "Você já tem um pedido aberto com esse profissional pra esse dia e período.", "A data desse pedido já passou.", e uma pra cada ação fora de hora ("Esse pedido não está esperando proposta.", "Não há proposta em aberto pra responder.", "Esse pedido já foi encerrado." e assim por diante).
- **404**: pedido que não existe ou que não é da pessoa; profissional que não existe ou com perfil incompleto (o mesmo critério da busca).

## 3. Telas (tarefa 14)

Pasta nova `features/orders/`, e `core/orders/` com os modelos, o serviço (`OrdersApi`) e os nomes em português dos status, tipos e modalidades (no estilo do `day-periods.ts` do Gabriel).

### Novo pedido (`/pedidos/novo?profissional=<id>&data=<yyyy-MM-dd>`, só Cliente)

```
+-------------------------------------------------------------+
| (foto) Ana Souza            Sábado, 10 de dezembro          |
|        Blumenau, SC         A partir de R$ 180              |
+-------------------------------------------------------------+
| Período:        [ Tarde ]  [ Noite ]   (só os livres do dia) |
| Tipo:           ( ) Marmitas da semana  ( ) Festa ou evento |
| Modalidade:     ( ) Só cozinha          ( ) Leva ingredientes|
| Pessoas:        [ 20 ]                                       |
| Descrição:      [..........................................] |
|                                         [Enviar pedido]     |
| Você só paga depois de aceitar a proposta do profissional.  |
+-------------------------------------------------------------+
```

- Carrega o perfil público do Gabriel (`ProfessionalsApi.getById`), que já traz os períodos livres de cada dia. Só os períodos livres daquele dia aparecem.
- Se o dia não estiver mais livre (ou o link vier sem profissional ou data), mostra um aviso com o botão "Escolher outro dia", que volta pro perfil público.
- Enviou, vai direto pra tela do pedido.

### Meus pedidos (`/pedidos`, Cliente e Profissional)

- Lista com a outra pessoa (foto e nome), dia e período, tipo, número de pessoas, o status com cor e a última novidade.
- Duas abas: **Em andamento** e **Encerrados** (concluídos, recusados, cancelados e os que passaram da data).
- Vazio: pro cliente, "Você ainda não fez pedidos" com o botão "Buscar profissionais"; pro chef, "Nenhum pedido ainda" e o link pro Meu Perfil.

### Tela do pedido (`/pedidos/:id`, rota nova)

```
+----------------------------------+---------------------------+
| [Proposta enviada]               | Proposta                  |
| Ana Souza  · Sáb, 10/12 · Noite  |  4 h de trabalho          |
| Festa ou evento · Leva ingred.   |  Inclui: carnes, ...      |
| 20 pessoas                       |  Valor do serviço R$ 400  |
| "Jantar de aniversário..."       |  Taxa do cliente  R$ 20   |
+----------------------------------+  Total do cliente R$ 420  |
| Conversa                         |  Taxa do chef     R$ 20   |
|  Carla: Olá! ...         10:02   |  Chef recebe      R$ 380  |
|  Ana:   Oi, Carla ...    10:05   |                           |
|  [ escreva uma mensagem ] [Enviar]| [Aceitar] [Recusar]       |
|                                  | [Cancelar pedido]         |
+----------------------------------+---------------------------+
```

- **Dados do pedido** no topo, com o status em destaque e, quando houver, o motivo de recusa ou cancelamento.
- **Proposta:** a proposta em aberto (ou a aceita) com as linhas acima; as recusadas ficam num "Propostas anteriores", fechado.
- **Formulário de proposta** (chef, quando pode enviar): horas, ingredientes e valor do serviço (o `MoneyInput` do Gabriel), com a **prévia ao vivo** da taxa e de quanto ele recebe.
- **Botões** só os que vêm em `actions`. Recusar e cancelar pedem confirmação, com o motivo opcional.
- **Pagar:** quando vier `"Pay"`, aparece o lugar do botão "Pagar R$ 420", desligado, com "O pagamento chega na próxima etapa." O Gabriel só liga o clique na tarefa 15.
- **Conversa:** mensagens em ordem, as minhas de um lado e as da outra pessoa do outro, com a hora. Campo de texto e "Enviar". Com o pedido encerrado, só leitura.
- **Atualização:** a tela busca o pedido e as mensagens de novo a cada 15 segundos enquanto está aberta (e quando a aba volta a ficar visível). Sem WebSocket.

## 4. Pontos de decisão

1. **A taxa no Domain, com os números no `appsettings`** (seção 1), está bom?
2. **Valor mínimo do serviço.** Com o mínimo de R$ 5 do chef, um serviço de R$ 4 faria o chef receber um valor negativo, e o Domain da tarefa 12 já recusa isso. Sugiro a validação dizer "O valor do serviço deve ser maior que a taxa mínima do profissional (R$ 5,00)." Ou prefere um valor mínimo fixo maior, tipo R$ 20?
3. **Quem vê o quê na proposta.** O pedido diz "valor do serviço, taxa, total do cliente e quanto o chef recebe". Sugiro os dois verem as quatro linhas (transparência: os dois sabem quanto a plataforma fica). A alternativa é cada um ver só a própria taxa.
4. **`actions` calculado pela API** em vez de o Angular repetir as regras de status: está bom?
5. **Atualizar a conversa a cada 15 segundos** (sem WebSocket) está bom pro MVP?
6. **Pedido repetido:** bloquear o mesmo cliente de abrir dois pedidos em aberto pro mesmo chef, dia e período, ok?
7. **Perfil incompleto não recebe pedido** (o mesmo critério da busca: cidade, UF, preço e especialidade), ok?

## Decisões

1. A taxa fica no Domain (`ServiceFeeRule`) e os números no `appsettings` (seção `ServiceFee`), lidos pelo padrão de opções, como o JWT e o mapa. É o jeito mais comum em .NET.
2. O valor do serviço tem que ser maior que a taxa mínima do profissional.
3. **Cada lado vê só a própria taxa** (e não as quatro linhas, como estava no rascunho da tela): o cliente vê valor do serviço, taxa e total; o chef vê valor do serviço, taxa e quanto recebe. A API nem manda os números do outro lado. A prévia da taxa também devolve só o lado de quem pergunta.
4. `actions` calculado pela API.
5. A conversa atualiza a cada 15 segundos, sem WebSocket.
6. O mesmo cliente não abre dois pedidos pro mesmo chef, dia e período.
7. Perfil incompleto não recebe pedido.

## 5. Como vai ser registrado e testado

- `.md` comentados nesta pasta: `parte-1-taxa-e-dominio.md`, `parte-2-rotas.md` e `parte-3-telas.md`, no formato dos passos anteriores.
- **Testes do backend:** a regra da taxa com os três exemplos do README e os mínimos; o service dos pedidos com fakes (criar, listar só os seus, 404 pra pedido alheio, cada ação no status certo e errado, mensagens, as `actions` de cada papel em cada status); a configuração inválida.
- **Testes do frontend:** o serviço `OrdersApi`; novo pedido (só períodos livres, erros por campo); meus pedidos (abas); tela do pedido (botões conforme `actions`, prévia da taxa, enviar mensagem).
- **Teste de verdade** com a API e o MariaDB: a Carla pede à Ana, conversam, a Ana manda proposta, a Carla recusa, a Ana manda outra, a Carla aceita (fica "Aguardando pagamento", com o lugar do botão de pagar); o Diego e a Carla pedem o mesmo dia e período; um terceiro usuário não enxerga o pedido.
- **No fim:** na pasta `backend`, `dotnet test` e `dotnet format --verify-no-changes ...`; na pasta `frontend`, `npx prettier --check src --end-of-line auto`, `npx ng build --configuration production` e `npx ng test --watch=false`. Depois, push e PR, **sem merge**.
