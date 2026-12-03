# Chef Express — Plataforma de Gastronomia Sob Demanda

TCC Devs2Blu. Plataforma que conecta clientes a profissionais de gastronomia autônomos (eventos e marmitas semanais): busca com filtros, negociação com proposta, pagamento simulado e avaliação.

| Camada     | Tecnologia                                            | Pasta                      | Status              |
|------------|-------------------------------------------------------|----------------------------|---------------------|
| Back-end   | C# / .NET 10 (API REST) + EF Core 9 (Pomelo)          | [`backend/`](backend/)     | 🟡 fundação + login |
| Banco      | MariaDB 11.8                                          | `docker-compose.yml`       | ✅                  |
| Front-end  | Angular 22 + Angular Material (tema próprio)          | [`frontend/`](frontend/)   | 🟡 login + busca    |
| Infra      | Docker Compose + GitHub Actions (K8s planejado)       | [`infra/`](infra/)         | 🟡 parcial          |

## Fluxo de trabalho

- `main` recebe apenas código revisado, via Pull Request.
- Cada integrante trabalha em uma branch própria (ex.: `gabriel/backend-foundation`) e abre um PR para a `main`.

---

## Como rodar

### Pré-requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download) (qualquer 10.0.1xx ou superior)
- [Docker](https://docs.docker.com/get-docker/) + Docker Compose (ou um MariaDB local)
- [Node.js](https://nodejs.org/) 24 LTS (ou 22.22+/26+) para o front-end

> **Arch Linux:** além do pacote `dotnet-sdk`, instale `aspnet-runtime` **e** `aspnet-targeting-pack`.
> Sem o targeting pack o build falha com `NETSDK1226: Prune Package data not found ... Microsoft.AspNetCore.App`.

### Opção A — tudo no Docker

```bash
docker compose up -d --build
```

- Site (Angular): http://localhost:4200
- API: http://localhost:5094
- Documentação interativa (Scalar): http://localhost:5094/scalar
- MariaDB: `localhost:3306` (usuário/senha `chefexpress`)

As *migrations* são aplicadas automaticamente quando a API sobe.

### Opção B — banco no Docker, API local (recomendado para desenvolver)

```bash
docker compose up -d db
cd backend
dotnet tool restore                       # instala o dotnet-ef (versão fixada no projeto)
dotnet run --project src/ChefExpress.Api  # abre o /scalar no navegador
```

No ambiente `Development` a API já usa `localhost:3306` e aplica as migrations sozinha
(veja `backend/src/ChefExpress.Api/appsettings.Development.json`).

### Contas de teste (só em desenvolvimento)

Ao subir a API em `Development` (opção A ou B), as contas abaixo são criadas automaticamente se ainda não
existirem (`Database:SeedDevelopmentData`). **Senha de todas: `Senha123`.**
As datas da agenda são **relativas ao dia em que a API sobe**: a cada início, a agenda das contas de teste é
reposicionada para hoje, então os cenários nunca ficam velhos. Em quase todos os perfis, **daqui a 7 dias** está livre,
para testar o filtro de data. Dias com **período reservado** e dias **passados** nunca são apagados (reservas feitas nos
testes ficam, e um período reservado nunca é desfeito); só somem dias livres futuros que não estão na lista. Os dados ficam em
[`DevSeedData.cs`](backend/src/ChefExpress.Infrastructure/Persistence/Seeding/DevSeedData.cs): para um cenário novo,
acrescente uma conta lá.

| E-mail | Perfil | Nome | Para testar |
|--------|--------|------|-------------|
| `cliente@chefexpress.dev` | Cliente | Carla Mendes | Cliente principal: busca, pedidos, pagamento e avaliação |
| `cliente2@chefexpress.dev` | Cliente | Diego Ramos | Segundo cliente: dois clientes disputando a mesma data, conversas separadas |
| `chef@chefexpress.dev` | Profissional | Ana Souza | Profissional principal: perfil completo, várias datas livres; **daqui a 10 dias só a manhã está reservada** (reserva por período) |
| `chef.churrasco@chefexpress.dev` | Profissional | Bruno Costa | Data já reservada: não aparece na data compartilhada, aparece nas outras |
| `chef.confeitaria@chefexpress.dev` | Profissional | Juliana Alves | Duas habilidades; bairro diferente na mesma cidade |
| `chef.gaspar@chefexpress.dev` | Profissional | Marcos Lima | Cidade vizinha (~11 km): busca por raio; o mais barato |
| `chef.pomerode@chefexpress.dev` | Profissional | Helena Schmitt | Mais longe (~23 km): fica fora de um raio pequeno |
| `chef.premium@chefexpress.dev` | Profissional | Rafael Duarte | Preço alto (casamentos), ~91 km: testa o preço máximo; todas as habilidades |
| `chef.saopaulo@chefexpress.dev` | Profissional | Patrícia Nunes | Outro estado (SP): filtro por UF |
| `chef.ocupado@chefexpress.dev` | Profissional | Lúcia Ferreira | Agenda toda reservada: nunca aparece quando há filtro de data |
| `chef.sem-agenda@chefexpress.dev` | Profissional | Tiago Rocha | Só datas passadas: sem disponibilidade futura |
| `chef.sem-mapa@chefexpress.dev` | Profissional | Eduardo Pires | Sem coordenadas (falha no mapa): só aparece pelo filtro de cidade; nome com acento |
| `chef.novo@chefexpress.dev` | Profissional | Fernanda Dias | Acabou de se cadastrar: perfil vazio, não deve aparecer na busca |

**Pedidos de demonstração** (`DevSeedOrders`, para a apresentação):

- **Histórico avaliado:** 9 pedidos já concluídos e avaliados, de 6 a 40 dias atrás. Ana 4,7 (3), Juliana 4,5 (2),
  Marcos 5,0 (2), Bruno 4,0 (1) e Rafael 5,0 (1). Helena, Patrícia e Eduardo ficam sem avaliação de propósito, pra busca
  mostrar os dois estados. É criado uma vez por chef, só enquanto ele não tem nenhuma avaliação.
- **Pedido pago de hoje:** Carla e Ana, à noite, já pago (3 h × R$ 180 + R$ 120 de ingredientes), com conversa. Serve
  pra mostrar ao vivo o fim do fluxo: entre como a Ana e clique em "Marcar como realizado"; depois, como a Carla, em
  "Confirmar que foi realizado" e avalie. Um novo é criado a cada dia em que a API sobe.

Para recriar tudo do zero: apague o banco (`docker compose down -v`, ou `DROP DATABASE chefexpress;` no MariaDB local)
e suba a API de novo.

### Front-end (Angular)

Com a API rodando (opção B):

```bash
cd frontend
npm install
npm start        # http://localhost:4200 — /api é repassado para localhost:5094 (proxy.conf.json)
```

Detalhes (tema, estrutura, sessão): [`frontend/README.md`](frontend/README.md).

### Testes

```bash
cd backend && dotnet test
cd frontend && npx ng test --watch=false
```

---

## Arquitetura do back-end

Usamos **Clean Architecture "enxuta"** (na prática, *Ports & Adapters* / Hexagonal):
as regras de negócio ficam no centro e não conhecem banco, HTTP ou bibliotecas externas.

```
backend/
├── src/
│   ├── ChefExpress.Domain/          # Entidades e regras puras (Users, Professionals, Geography)
│   ├── ChefExpress.Application/     # Casos de uso, DTOs, validação e INTERFACES (ports)
│   ├── ChefExpress.Infrastructure/  # Implementações (adapters): EF Core + MariaDB, JWT/senha, Nominatim
│   └── ChefExpress.Api/             # Controllers, CORS, autenticação JWT, OpenAPI, health checks
└── tests/
    └── ChefExpress.UnitTests/       # Uma pasta por camada: Domain/, Application/, Infrastructure/
```

**Regra de dependência:** `Api → Application → Domain` e `Infrastructure → Application`.
O `Domain` não depende de ninguém; o `Application` só conhece interfaces (ex.: `IUnitOfWork`, repositórios).
A `Api` também referencia a `Infrastructure`, mas só para montar a aplicação (`AddInfrastructure`, opções do JWT);
controllers usam apenas o `Application` (*services* e contratos como `AuthClaims`).

Por que assim:

- **Testável:** casos de uso podem ser testados sem banco, usando *fakes* das interfaces.
- **Troca de tecnologia sem dor:** um adapter (repositório, serviço de mapas, hash de senha) pode ganhar
  outra implementação na `Infrastructure` sem mexer em `Application` e `Domain`.
- **Sem cerimônia desnecessária:** nada de MediatR/CQRS; um *service* por módulo é suficiente para o MVP.

### Convenções

- **Código em inglês**, mensagens para o usuário final em **português**.
- Erros esperados (validação, não encontrado, conflito) **não são exceções**: o caso de uso retorna
  `Result<T>` com um `Error` (`Application/Common`), e o controller converte com `this.ToProblem(error)`
  para [ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) com o status HTTP certo.
  O campo `code` (ex.: `Profile.NotFound`) é estável e pode ser usado pelo Angular.
- Exceções inesperadas viram `500` em ProblemDetails (`GlobalExceptionHandler`), sem vazar detalhes internos.
- Datas da agenda são **dias fechados** (`DateOnly` → coluna `date`), conforme o Risco 2 do planejamento.
  Cada dia guarda os **períodos** oferecidos (`DayPeriods`: manhã, tarde, noite; flags na coluna `Periods`,
  padrão = dia todo). Não há horário exato: o período é só uma faixa do dia.
- **A reserva é por período, não pelo dia inteiro.** O pagamento reserva só o período do pedido
  (`BookedPeriods`, flags, sempre dentro de `Periods`); os outros períodos do dia continuam livres para outros pedidos.
  Livre = oferecido e não reservado (`FreePeriods`; nas consultas, `Periods ^ BookedPeriods`). Detalhes em
  [`docs/reserva-por-periodo/plano.md`](docs/reserva-por-periodo/plano.md).
- Configuração sensível vem de **variáveis de ambiente** (`ConnectionStrings__Default`, ...).
  Cada seção de configuração tem uma classe `*Options` com `SectionName`, registrada como `IOptions<T>` (`AddSettings`).
- **Formatação** segue o `.editorconfig` (ex.: `using` do `System` primeiro, em grupos). Antes do commit:
  `cd backend && dotnet format` — o CI recusa código fora do padrão (`dotnet format --verify-no-changes`).

### Como adicionar um módulo

1. `Domain`: métodos de negócio na entidade.
2. `Application/<Modulo>/`: DTOs, `I<Nome>Service.cs` + `<Nome>Service.cs` (um arquivo cada), e a interface do repositório em `Abstractions/Persistence`. Registrar em `Application/DependencyInjection.cs`.
3. `Infrastructure/Persistence/Repositories/`: implementação do repositório. Registrar em `Infrastructure/DependencyInjection.cs`.
4. `Api/Controllers/`: controller fino que só chama o service.
5. Se mudou o banco, crie a migration:
   ```bash
   cd backend
   dotnet ef migrations add NomeDaMudanca -p src/ChefExpress.Infrastructure -s src/ChefExpress.Api -o Persistence/Migrations
   ```
6. Testes em `tests/ChefExpress.UnitTests/<Camada>/`.

---

## Banco de dados (migrations `InitialCreate`, `AddProfileLocation`, `AddUserAuthentication`, `UseClientGeneratedIds`, `AddOrders`, `BookByPeriod`, `AddOrderPayment`, `AddOrderReviews` e `ProposalByHour`)

| Tabela                  | Conteúdo                                                                 |
|-------------------------|--------------------------------------------------------------------------|
| `users`                 | Nome, e-mail (único), hash da senha, perfil (`Client`/`Professional`), data de criação |
| `professional_profiles` | 1:1 com usuário — descrição, cidade/UF, bairro (opcional), preço base    |
| `skills`                | Habilidades gastronômicas (lista inicial já inserida pela migration)     |
| `professional_skills`   | N:N entre profissionais e habilidades                                    |
| `available_dates`       | Agenda: um registro por dia, com os períodos oferecidos (`Periods`) e os já pagos (`BookedPeriods`) |
| `orders`                | Pedido: cliente, profissional, dia e período, tipo de serviço, modalidade, número de pessoas, descrição e status |
| `order_messages`        | Conversa do pedido: autor, texto e data/hora |
| `order_proposals`       | Propostas do profissional (várias por pedido): horas, ingredientes, valor, taxas e a regra usada no cálculo |

A migration `AddProfileLocation` adiciona `Latitude`/`Longitude` (opcionais, com índice) em `professional_profiles`.

A migration `BookByPeriod` troca o `IsBooked` (dia inteiro) por `BookedPeriods`: um dia que estava reservado vira
"todos os períodos que ele oferecia" reservados.

A migration `AddOrders` (tarefa 12) cria as tabelas de pedidos. Os **status do pedido**, quem muda cada um e quando,
estão em [`docs/tarefa-12/passo-1-status-e-tabelas.md`](docs/tarefa-12/passo-1-status-e-tabelas.md): é a referência
para as tarefas 13, 15 e 16. As regras ficam nos métodos da classe `Order` (Domain), com uma versão `Can...` de cada
uma para os services responderem com erro em português antes de mudar o status.

Os índices para a busca com filtros (tarefa 9) — cidade/UF, preço e data — já estão criados.

**Duas convenções do `AppDbContext` que valem para todas as tabelas:**

- **Ids gerados no código** (`Entity.Id = Guid.NewGuid()`, configurado com `ValueGeneratedNever`). Assim, um filho novo
  adicionado a um registro que já está no banco (um dia livre, uma mensagem do pedido) vira `INSERT`. Antes, o EF o
  tratava como existente e o `SaveChanges` falhava com `DbUpdateConcurrencyException`. A migration
  `UseClientGeneratedIds` só atualiza o modelo; não muda nenhuma coluna.
- **`DateTime` sempre em UTC.** O MariaDB não guarda o "tipo" da data, então ao ler marcamos como UTC
  (`UtcDateTimeConverter`) e o JSON sai com `Z` (ex.: `2026-11-29T22:03:11Z`). Datas da agenda são `DateOnly` e não
  mudam.

---

## Geolocalização e proximidade (OpenStreetMap)

Cada perfil profissional guarda uma **localização aproximada** (centro do bairro ou da cidade) para a busca
"profissionais perto de mim". As coordenadas vêm do [Nominatim](https://nominatim.org/) (OpenStreetMap).

**Como funciona**

1. Ao salvar o perfil, `profile.UpdateAddress(cidade, uf, bairro)` devolve `true` se o endereço mudou
   (e já limpa a localização antiga).
2. Nesse caso, chame `IProfileLocationService.RefreshLocationAsync(profile)`, que:
   - busca a **cidade** (busca estruturada `city=` + `state=`);
   - se houver bairro, busca o **bairro dentro dos limites da cidade** (ruas nunca casam). Se não achar, usa o centro da cidade;
   - grava as coordenadas **arredondadas a 3 casas (~110 m)**, nunca um endereço exato (LGPD).
3. Depois, `unitOfWork.SaveChangesAsync()`. **Se o mapa falhar, salve o perfil mesmo assim**: ele fica sem
   coordenadas e a busca usa o filtro de cidade/UF. O `Result` traz `Geocoding.NotFound` (404) ou
   `Geocoding.Unavailable` (503), caso queira avisar o usuário.

**Busca (tarefa 9)**: `ProximityQueryExtensions` (em `Infrastructure/Persistence/Queries`), tudo em SQL:

```csharp
var origem = new GeoPoint(lat, lon);                 // geolocalização do navegador
var perfis = await db.ProfessionalProfiles
    .WithinRadius(origem, raioKm)                    // caixa (usa índice) + distância exata (haversine)
    .OrderByDistanceFrom(origem)
    .ToListAsync(ct);
var km = origem.DistanceKmTo(perfil.Location!.Value); // "~3 km de você"
```

**Regras de uso do servidor público** ([política](https://operations.osmfoundation.org/policies/nominatim/)), já tratadas no código:
no máximo **1 requisição/s** (limitador global), `User-Agent` identificando o app, **cache** das respostas
(7 dias; "não encontrado": 1 h), *retry*/*timeout*/*circuit breaker* (`Microsoft.Extensions.Http.Resilience`).
Nada de geocodificação em massa: só chamamos ao salvar um perfil, nunca durante a busca.

**Configuração** (seção `Geocoding` do `appsettings.json`, ou variáveis `Geocoding__*`):

| Chave                  | Padrão                                  | Para quê |
|------------------------|-----------------------------------------|----------|
| `Enabled`              | `true`                                  | `false` desliga as chamadas (perfis ficam sem coordenadas) |
| `BaseUrl`              | `https://nominatim.openstreetmap.org/`  | Trocar por um Nominatim próprio (Docker) |
| `UserAgent`            | `ChefExpress/1.0 (TCC Devs2Blu)`        | Identificação exigida pela política |
| `ContactEmail`         | vazio                                   | E-mail da equipe enviado como `email=` (recomendado) |
| `MaxRequestsPerSecond` | `1`                                     | `0` = sem limite (só para servidor próprio) |

---

## Endpoints disponíveis

| Método | Rota            | Descrição                            |
|--------|-----------------|--------------------------------------|
| GET    | `/health/live`  | A API está no ar                     |
| GET    | `/health/ready` | A API consegue falar com o MariaDB   |
| GET    | `/scalar`       | Documentação interativa (só em dev)  |
| POST   | `/api/auth/register` | Cadastro (Cliente ou Profissional); já devolve o token |
| POST   | `/api/auth/login`    | Login com e-mail e senha                               |
| GET    | `/api/auth/me`       | Usuário logado (exige `Authorization: Bearer <token>`) |
| GET    | `/api/skills`        | Habilidades gastronômicas                              |
| GET    | `/api/professionals` | Busca com filtros (pública), paginada                  |
| GET    | `/api/professionals/{id}` | Perfil público do profissional                    |
| GET    | `/api/professionals/me` | Meu Perfil: perfil do Profissional logado            |
| PUT    | `/api/professionals/me` | Meu Perfil: salva o formulário inteiro               |
| GET    | `/api/professionals/me/available-dates` | Agenda: dias livres de hoje em diante  |
| PUT    | `/api/professionals/me/available-dates/{date}` | Agenda: coloca o dia ou troca os períodos |
| DELETE | `/api/professionals/me/available-dates/{date}` | Agenda: tira o dia                |
| POST   | `/api/orders` | Pedidos: o cliente cria um pedido num período livre |
| GET    | `/api/orders` | Pedidos: os meus (como cliente ou como profissional) |
| GET    | `/api/orders/{id}` | Pedidos: abre um pedido, com as propostas e as ações permitidas |
| GET/POST | `/api/orders/{id}/messages` | Pedidos: conversa |
| POST   | `/api/orders/{id}/proposals` | Pedidos: o profissional envia a proposta |
| POST   | `/api/orders/{id}/proposal/accept` e `/proposal/reject` | Pedidos: o cliente responde a proposta |
| POST   | `/api/orders/{id}/decline` e `/cancel` | Pedidos: o profissional recusa; o cliente cancela |
| GET    | `/api/orders/service-fee` | Pedidos: a taxa do meu lado, pra prévia na tela |

### Busca de profissionais (tarefa 9)

`GET /api/professionals` — todos os filtros são opcionais e se somam:

| Parâmetro | Exemplo | Regra |
|-----------|---------|-------|
| `skillId` | `4` | Tem a habilidade (ids em `GET /api/skills`) |
| `date` | `2026-12-06` | Com algum período **livre** (oferecido e não reservado) nesse dia; de hoje em diante |
| `period` | `Evening` | Livre (e não reservado) nesse período (`Morning` até 12h, `Afternoon` 12h–18h, `Evening` a partir das 18h): no dia de `date` ou, sem data, em algum dia futuro |
| `maxPrice` | `300` | Preço base até esse valor |
| `state`, `city` | `SC`, `Blumenau` | UF e cidade (ignora maiúsculas e acentos: `jaragua` = `Jaraguá`) |
| `latitude`, `longitude`, `radiusKm` | `-26.92`, `-49.07`, `15` | Até X km de um ponto (padrão 30, máx. 300); ordena por distância e devolve `distanceKm` |
| `page`, `pageSize` | `1`, `12` | Paginação (máx. 50 por página) |

- Só entram perfis **completos** (cidade, UF, preço e ao menos uma habilidade) com **algum período livre de hoje em diante**.
  Período reservado não conta: um dia com só a manhã reservada continua aparecendo para a tarde e a noite.
- Sem ponto de referência, a ordem é **preço (menor primeiro)**. Perfis sem coordenadas só aparecem pelo filtro de cidade/UF.
- "Hoje" segue o **horário de Brasília**, não o relógio do servidor (que no Docker está em UTC).
- Resposta: `{ items, page, pageSize, totalCount, totalPages }`; cada item traz `nextAvailableDate`
  (a data filtrada ou o próximo dia livre) e `nextAvailablePeriods` (períodos livres nesse dia, ex.: `["Morning","Evening"]`). `averageRating`/`reviewCount` vêm das avaliações (tarefa 16).
- `GET /api/professionals/{id}`: mesmos dados + `availableDates` (próximos dias livres, cada um `{ date, periods }`) e `memberSince`;
  `404 Professional.NotFound` se o perfil não existir ou estiver incompleto.

### Meu Perfil e agenda do Profissional (tarefas 6 e 7)

Rotas só para Profissional logado (sem token: 401; Cliente: 403). O usuário vem do token, nunca da rota.

- `GET /api/professionals/me`: perfil para edição, com `isComplete` (já aparece na busca) e `hasLocation` (o mapa achou a cidade).
- `PUT /api/professionals/me`: salva descrição (obrigatória), valor da hora (até R$ 10.000), cidade, UF, bairro e `skillIds`.
- `GET /api/professionals/me/available-dates`: dias de hoje em diante, em ordem, cada um `{ date, periods, bookedPeriods }`
  (`periods` = todos os oferecidos, reservados incluídos; `bookedPeriods` = os já pagos).
- `PUT /api/professionals/me/available-dates/2026-12-20` com `{ "periods": ["Morning", "Evening"] }`: coloca o dia
  ou troca os períodos dele (200 com o dia salvo). Aceita de hoje até 6 meses à frente, no horário de Brasília.
  Num dia com reserva, os períodos livres podem mudar, mas os reservados têm que continuar na lista.
- `DELETE /api/professionals/me/available-dates/2026-12-20`: tira o dia (204).
- Erros (campo `code`): `Validation` (400, com `errors` por campo, em português), `Agenda.PeriodBooked` (409: o PUT
  tirou um período reservado), `Agenda.DateBooked` (409: dia com período reservado não pode ser removido),
  `Agenda.DateNotFound` (404: o dia não está na agenda).
- A tela que usa essas rotas é a `/meu-perfil` do Angular (tarefa 8): formulário do perfil e calendário da agenda.
- O passo a passo de cada tarefa, com o código comentado, está em `docs/tarefa-6`, `docs/tarefa-7` e `docs/tarefa-8`.

### Pedidos, conversa e proposta (tarefas 13 e 14)

Rotas em `api/orders`, para usuário logado. O usuário vem do token; **pedido de outra pessoa responde 404**.

- `POST /api/orders` (só Cliente): `{ professionalId, date, period, serviceType, serviceMode, guestCount, description }`.
  O período tem que estar livre na agenda do chef (reserva por período), o perfil tem que estar completo e o mesmo cliente
  não pode ter dois pedidos abertos pro mesmo chef, dia e período. Tipos: `WeeklyMeals` (marmitas) ou `Event` (festa);
  modalidades: `CookOnly` (só cozinha) ou `FullService` (leva ingredientes e utensílios).
- O pedido aberto traz **`actions`**: o que quem está logado pode fazer agora (`SendMessage`, `SendProposal`, `Decline`,
  `AcceptProposal`, `RejectProposal`, `Cancel`, `Pay`, `MarkDelivered`, `Complete`). A tela só mostra esses botões.
  `Review` aparece pro cliente no pedido concluído e ainda não avaliado.
- **Cada lado vê só a própria taxa:** o cliente recebe `clientFee` e `clientTotal`; o profissional, `professionalFee` e
  `professionalNet`. Os números do outro lado vêm `null`.
- **Taxa:** `ServiceFee` no `appsettings.json` (`ClientPercent`, `ClientMinimum`, `ProfessionalPercent`,
  `ProfessionalMinimum`; percentual como fração, 0,05 = 5%). A regra fica em `ServiceFeeRule` (Domain); número inválido
  impede a API de subir. O valor do serviço tem que ser maior que a taxa mínima do profissional.
- **Proposta por hora:** `POST /api/orders/{id}/proposals` com `{ hours, ingredients, hourlyRate, ingredientsCost? }`.
  O valor do serviço é calculado: **horas × valor da hora + custo dos ingredientes**, e as taxas incidem sobre ele.
  O valor da hora começa no do perfil (`professional.hourlyRate` no pedido) e o chef pode ajustar; o custo dos
  ingredientes só vale em "Leva tudo" (`FullService`), em "Só cozinha" tem que ser zero. A proposta guarda o valor da
  hora e o custo usados (migration `ProposalByHour`; propostas antigas ficaram com `valor / horas` e custo zero).
- **Pagamento simulado (tarefa 15):** `POST /api/orders/{id}/pay` (só o cliente do pedido, com a proposta aceita).
  Nada é cobrado de verdade. Numa só gravação: o pedido vira `Confirmed` (com `paidAt`), o período do pedido fica
  reservado na agenda do chef (só aquele período, o resto do dia continua livre) e os outros pedidos abertos pro mesmo
  chef, dia e período são cancelados com o motivo "Outro cliente reservou esse período.".
  Dois clientes pagando o mesmo período ao mesmo tempo: o `BookedPeriods` do dia é token de concorrência, então só o
  primeiro grava; o segundo recebe `409 Order.PeriodTaken` e nada é cobrado.
- **Conclusão e avaliação (tarefa 16):** `POST /api/orders/{id}/deliver` (profissional, a partir do dia do pedido),
  `POST /api/orders/{id}/complete` (cliente confirma) e `POST /api/orders/{id}/review` (cliente, uma vez:
  `{ rating: 1..5, comment? }`). A busca e o perfil público mostram a nota média e a quantidade; o perfil traz as
  últimas 10 avaliações, só com o primeiro nome do cliente.
- Erros (campo `code`): `Validation` (400 por campo), `Order.NotFound` (404), `Order.ClientsOnly`, `Order.ClientOnly`,
  `Order.ProfessionalOnly` (403), `Order.PeriodNotFree`, `Order.PeriodTaken`, `Order.Duplicate`, `Order.Expired`,
  `Order.Closed`, `Order.InvalidStatus` (409).
- Telas: `/pedidos/novo` (a partir do perfil público), `/pedidos` (abas Em andamento e Encerrados) e `/pedidos/:id`
  (dados, conversa que atualiza a cada 15 s, proposta e botões; o cliente paga ali, com uma confirmação antes).
  Passo a passo em `docs/tarefa-13-14`.

Exemplos prontos em `backend/src/ChefExpress.Api/ChefExpress.Api.http`.

**CORS:** liberado para `http://localhost:4200` (configurável em `Cors:AllowedOrigins`).

---

## Backlog — Semana 1 (Fundação e Acesso)

| # | Tarefa                                      | Responsável   | Status |
|---|---------------------------------------------|---------------|--------|
| 1 | Projeto Back-end (C#) e conexão com MariaDB | Gabriel       | ✅     |
| 2 | Tabelas iniciais via migrations             | Gabriel       | ✅     |
| 3 | Projeto Front-end (Angular)                 | Gabriel       | ✅     |
| 4 | Cadastro e Login no Back-end                | Marco         | ✅     |
| 5 | Telas de Cadastro e Login (Angular) + integração | Gabriel  | ✅     |

## Backlog — Semanas seguintes (MVP)

Divisão por **fatias completas** (back-end + tela de cada funcionalidade), para cada um avançar sem esperar o outro.
Cada um continua no que já conhece: o Marco fez a autenticação, que é a base do perfil e dos pedidos; o Gabriel fez a
geolocalização, que é a base da busca.

| #  | Tarefa                                            | Horas | Responsável | Status |
|----|---------------------------------------------------|-------|-------------|--------|
| 6  | Rotas de perfil e habilidades (C#)                | 2h    | Marco       | ✅     |
| 7  | Rotas da agenda de datas livres (C#)              | 2h    | Marco       | ✅     |
| 8  | Tela "Meu perfil e agenda" (Angular)              | 3h    | Marco       | ✅     |
| 9  | Busca com filtros combinados (C# + MariaDB)       | 3h    | Gabriel     | ✅     |
| 10 | Tela de busca de profissionais (Angular)          | 3h    | Gabriel     | ✅     |
| 11 | Tela do perfil público do profissional (Angular)  | 2h    | Gabriel     | ✅     |
| 12 | Tabelas de pedidos e mensagens (C# + MariaDB)     | 2h    | Marco       | ✅     |
| 13 | Rotas de conversa e proposta, com a taxa (C#)     | 3h    | Marco       | ✅     |
| 14 | Tela de negociação / chat do pedido (Angular)     | 3h    | Marco       | ✅     |
| 15 | Pagamento simulado e reserva da data (C# + Angular) | 2h  | Gabriel     | ✅     |
| 16 | Rota de conclusão e avaliação (C#)                | 2h    | Gabriel     | ✅     |
| 17 | Tela de avaliação e nota média (Angular)          | 2h    | Gabriel     | ✅     |
| 18 | Revisão geral e teste do fluxo completo           | 2h    | Os dois     | ⏳     |

Total: Marco 15h, Gabriel 14h, mais 2h juntos na tarefa 18.

**Ordem e combinados entre as partes:**

- **Semana 2:** Marco faz 6 → 7 → 8; Gabriel faz 9 → 10 → 11 ao mesmo tempo. A rota pública de leitura do perfil
  (`GET /api/professionals/{id}`), usada na tarefa 11, fica com o Gabriel junto da busca. Enquanto a tarefa 6 não
  estiver pronta, a busca é testada com perfis inseridos direto no banco (script de dados de teste).
- **Semana 3:** Marco faz 12 → 13 → 14; Gabriel começa a 15 quando a proposta (13) existir e segue para 16 e 17.
  Combinar no início da semana os **status do pedido** (ex.: Aberto → Proposta enviada → Confirmado → Concluído),
  porque as tarefas 13, 15 e 16 dependem deles.
- **Tarefa 18** juntos, no fim.

### Autenticação (tarefa 4) — como usar

- **JWT (Bearer), sem estado.** `register` e `login` devolvem `{ accessToken, expiresAt, user }`.
  O Angular guarda o token e envia `Authorization: Bearer <token>`; `GET /api/auth/me` restaura a sessão.
- **Proteger um endpoint:** `[Authorize]`, ou só para um perfil: `[Authorize(Roles = nameof(UserRole.Professional))]`.
  O id do usuário vem da claim `sub` (`AuthClaims.UserId`).
- **Senha:** mínimo 8 caracteres, com letras e números; guardada com o hasher do ASP.NET Core Identity (PBKDF2 + salt).
- **Erros** (campo `code`): `Validation` (400, com `errors` por campo), `Auth.EmailAlreadyInUse` (409),
  `Auth.InvalidCredentials` (401 — mesma mensagem para e-mail inexistente e senha errada).
- **Profissional:** o cadastro já cria o `ProfessionalProfile` vazio, preenchido depois na tela "Meu Perfil e Agenda".
- **Chave de assinatura:** `Jwt:Key` (mínimo 32 bytes). Em dev já vem configurada; fora de dev, defina `Jwt__Key`
  (no Docker: `JWT_KEY` no `.env`). Sem chave válida a API não sobe, e **fora de `Development` a chave pública de
  desenvolvimento é recusada** (`JwtOptions.DevelopmentKey`).

## Pontos ainda em aberto (`[A VERIFICAR]` no planejamento)

- Nome oficial do app (provisório: **Chef Express**).
- Valores da taxa de serviço (percentual e mínimo de cada lado). A **regra** já está decidida, veja abaixo.
- Lista definitiva de habilidades (a atual está em `SkillConfiguration.cs`).
- Granularidade do filtro de local (cidade/UF já existe; bairro está como campo opcional).
- **Mensalidade para o profissional** no lugar da parte dele na taxa (proposta em discussão, veja "Em discussão").
- **Níveis (tiers) de profissionais e clientes**: entram no MVP ou ficam para depois? (veja "Em discussão").

## Decisões registradas

### Taxa de serviço (decidida em 29/11/2026)

> A parte do profissional está em reavaliação: veja a proposta de mensalidade em "Em discussão".

A taxa é **dividida entre cliente e profissional**, e cada lado paga `máximo(mínimo, percentual × valor do serviço)`:

- o **cliente** paga a sua parte **por cima** do valor do serviço;
- o **profissional** tem a sua parte **descontada** do que recebe;
- a taxa depende do **valor do pedido**, não do tipo de evento (por tipo seria fácil de burlar e criaria "saltos" de preço);
- os 4 números (percentual e mínimo de cada lado) ficam na **configuração**, sem mudar código (seção `ServiceFee` do
  `appsettings.json`; hoje com os valores do exemplo abaixo);
- ao enviar a proposta (tarefa 13), os valores calculados e a regra usada ficam **salvos na proposta**, para que mudar a taxa depois não altere propostas já enviadas.

Exemplo com valores ilustrativos (cliente 5%, mín. R$ 10; profissional 5%, mín. R$ 5):

| Pedido             | Cliente paga             | Profissional recebe      | Plataforma |
|--------------------|--------------------------|--------------------------|------------|
| Marmitas, R$ 120   | 120 + 10 = **R$ 130**    | 120 − 6 = **R$ 114**     | R$ 16      |
| Jantar, R$ 400     | 400 + 20 = **R$ 420**    | 400 − 20 = **R$ 380**    | R$ 40      |
| Casamento, R$ 8.000 | 8.000 + 400 = **R$ 8.400** | 8.000 − 400 = **R$ 7.600** | R$ 800 |

Referências: [Fiverr](https://help.fiverr.com/hc/en-us/articles/37553933600657-Paying-for-orders-extras-or-custom-offers) (taxa do comprador com valor mínimo + comissão do vendedor),
[Upwork](https://www.upwork.com/pricing) (taxa do cliente + 10% do freelancer),
[Airbnb](https://www.airbnb.com/help/article/104) (modelo dividido),
[Take a Chef](https://helpcenter.takeachef.com/understanding-our-18-commission) (18% do chef, referência do setor).

## Em discussão

Propostas analisadas, ainda sem decisão da equipe. Quando forem decididas, passam para "Decisões registradas"
(e para o backlog, se gerarem tarefas).

### Mensalidade para o profissional + percentual com mínimo para o cliente

**Proposta:** o profissional paga uma mensalidade fixa (em vez da parte dele na taxa de cada pedido) e o cliente
continua pagando `máximo(mínimo, percentual × valor)` por cima do serviço.

**Motivação da equipe:** evitar que o profissional aumente o preço para compensar a taxa.

**Análise:**

- **O aumento de preço não some:** qualquer custo fixo também é repassado ao preço. A diferença é que a mensalidade
  não cresce a cada pedido.
- **Ganho real: marmitas semanais.** Com percentual por pedido, depois do primeiro contato cliente e profissional têm
  motivo para combinar as próximas semanas fora do app (Risco 3 do planejamento). Com mensalidade, pedidos repetidos não
  custam nada a mais para o profissional. O cliente ainda paga percentual, então o mínimo dele deve ser baixo.
- **Risco: cobrar antes de o profissional ganhar algo.** Profissional novo, sem pedidos, paga todo mês; isso dificulta
  atrair cozinheiros no começo, e sem eles a busca fica vazia. Solução usual: **primeiro mês grátis** (ou plano grátis
  com limites). Regra prática citada em guias: assinatura é difícil de justificar para quem faz
  [menos de 4 negócios por ano](https://writing.pointnine.com/p/10-marketplace-monetisation-strategies). Quem faz
  marmitas semanais passa fácil; quem faz poucos casamentos por ano, não.
- **Quem já faz assim:** [Booksy](https://biz.booksy.com/en-us/pricing) (beleza: mensalidade fixa, sem comissão nas
  reservas do marketplace); [GetNinjas](https://tecnoblog.net/responde/como-funciona-o-getninjas/) também cobra o
  profissional antecipadamente (moedas), com
  [reclamações frequentes](https://www.reclameaqui.com.br/getninjas/plataforma-pessima-nao-presta-um-bom-atendimento-so-dificulta-a-conversa-pra-voce-desistir-de-tentar-o-reembolso_aJNYqtuJS6aLE2ad/)
  de quem paga e não fecha serviço. Num [levantamento dos 100 maiores marketplaces](https://www.sharetribe.com/academy/how-top-100-marketplaces-monetize/),
  cerca de metade cobra só comissão, 17% combinam comissão e assinatura e 16% usam só assinatura.
- **Impacto no projeto (estimativa ~4–6h):** tabela de assinatura (ativa/vencida), pagamento simulado da mensalidade,
  tela do plano; a busca (tarefa 9) esconde profissionais sem assinatura ativa; a proposta (tarefa 13) mostra só a taxa
  do cliente, o que é mais simples que a divisão.

**A decidir:** manter a taxa dividida (decisão atual) ou trocar a parte do profissional pela mensalidade; se trocar,
valor da mensalidade e se haverá mês grátis.

### Níveis (tiers) para profissionais e clientes

**Proposta:** níveis com benefícios, calculados por valor pago, frequência de uso e avaliações.

**Profissionais** (referências: [Superhost do Airbnb](https://www.airbnb.com/help/article/829/how-do-i-become-a-superhost)
e [níveis do Fiverr](https://help.fiverr.com/hc/en-us/articles/360010560118-Fiverr-s-new-level-system)):

- **Critérios:** pedidos concluídos, número de clientes **diferentes**, nota média (só depois de um mínimo de
  avaliações) e taxa de cancelamento. Para comparar: o Superhost exige 10+ estadias, nota 4,8 e menos de 1% de
  cancelamentos; o Nível 1 do Fiverr exige 5 pedidos, 3 clientes diferentes e nota 4,4.
- **Deixar o valor faturado de fora para profissionais:** se contar, chefs de casamento sobem de nível só por serem
  caros. Quantidade de pedidos e de clientes diferentes medem o mesmo esforço de forma mais justa.
- **Benefícios:** selo no perfil, posição melhor na busca, desconto na mensalidade ou na taxa.
- **Avaliação:** últimos 12 meses, reavaliada periodicamente (o Airbnb reavalia a cada trimestre); ao cair abaixo dos
  critérios, prazo para recuperar antes de descer de nível (o Fiverr dá 30 dias).

**Clientes:**

- **Critérios:** frequência (pedidos concluídos nos últimos 6–12 meses) e valor gasto. Avaliações ainda não servem:
  no planejamento só o cliente avalia o profissional, não o contrário.
- **Melhor benefício: taxa do cliente menor.** Liga os níveis ao modelo de taxa e ataca o maior vazamento: o cliente de
  marmitas semanais que vê a taxa cair tem menos motivo para combinar fora do app.
- **Atenção:** a Uber [encerrou seu programa gratuito de níveis](https://techcrunch.com/2022/08/14/uber-to-sunset-free-loyalty-program-in-favor-of-subscription-membership/)
  em 2022 e passou para assinatura paga, aparentemente por falta de retorno. Para o TCC o nível de cliente é uma boa
  demonstração; num produto real, manter os benefícios em descontos na taxa.

**Riscos:**

- **Pedidos falsos:** com pagamento simulado, dois amigos podem criar pedidos falsos para subir de nível. Exigir
  clientes diferentes e contar só avaliações de pedidos concluídos reduz isso.
- **Profissional novo enterrado na busca:** se o nível influenciar a ordem, dar um selo "Novo" para ele ser visto.

**Impacto no projeto (estimativa ~4–6h):** depende dos dados das tarefas 12–17 (pedidos e avaliações). Os níveis
podem ser calculados a partir desses dados quando forem exibidos, sem tabelas novas, com a regra num único lugar e os
limites na configuração (como a taxa). Seriam 1 ou 2 tarefas novas depois do MVP.

**A decidir:** entram no MVP (tarefas 19–20) ou ficam na lista "Depois" do planejamento; quais critérios e limites
usar em cada nível; quais benefícios.

