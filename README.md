# Chef Express — Plataforma de Gastronomia Sob Demanda

TCC Devs2Blu. Plataforma que conecta clientes a profissionais de gastronomia autônomos (eventos e marmitas semanais): busca com filtros, negociação com proposta, pagamento simulado e avaliação.

| Camada     | Tecnologia                                            | Pasta                      | Status              |
|------------|-------------------------------------------------------|----------------------------|---------------------|
| Back-end   | C# / .NET 10 (API REST) + EF Core 9 (Pomelo)          | [`backend/`](backend/)     | 🟡 fundação + login |
| Banco      | MariaDB 11.8                                          | `docker-compose.yml`       | ✅                  |
| Front-end  | Angular 22 + Angular Material (tema próprio)          | [`frontend/`](frontend/)   | 🟡 base + login     |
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
As datas da agenda são relativas ao dia em que a API sobe; em quase todos os perfis, **daqui a 7 dias** está livre,
para testar o filtro de data. Os dados ficam em
[`DevSeedData.cs`](backend/src/ChefExpress.Infrastructure/Persistence/Seeding/DevSeedData.cs): para um cenário novo,
acrescente uma conta lá.

| E-mail | Perfil | Nome | Para testar |
|--------|--------|------|-------------|
| `cliente@chefexpress.dev` | Cliente | Carla Mendes | Cliente principal: busca, pedidos, pagamento e avaliação |
| `cliente2@chefexpress.dev` | Cliente | Diego Ramos | Segundo cliente: dois clientes disputando a mesma data, conversas separadas |
| `chef@chefexpress.dev` | Profissional | Ana Souza | Profissional principal: perfil completo, várias datas livres |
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

## Banco de dados (migrations `InitialCreate`, `AddProfileLocation` e `AddUserAuthentication`)

| Tabela                  | Conteúdo                                                                 |
|-------------------------|--------------------------------------------------------------------------|
| `users`                 | Nome, e-mail (único), hash da senha, perfil (`Client`/`Professional`), data de criação |
| `professional_profiles` | 1:1 com usuário — descrição, cidade/UF, bairro (opcional), preço base    |
| `skills`                | Habilidades gastronômicas (lista inicial já inserida pela migration)     |
| `professional_skills`   | N:N entre profissionais e habilidades                                    |
| `available_dates`       | Agenda: um registro por dia livre, com `IsBooked` para o bloqueio após pagamento |

A migration `AddProfileLocation` adiciona `Latitude`/`Longitude` (opcionais, com índice) em `professional_profiles`.

Os índices para a busca com filtros (tarefa 9) — cidade/UF, preço e data — já estão criados.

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
| 6  | Rotas de perfil e habilidades (C#)                | 2h    | Marco       | ⏳     |
| 7  | Rotas da agenda de datas livres (C#)              | 2h    | Marco       | ⏳     |
| 8  | Tela "Meu perfil e agenda" (Angular)              | 3h    | Marco       | ⏳     |
| 9  | Busca com filtros combinados (C# + MariaDB)       | 3h    | Gabriel     | ⏳     |
| 10 | Tela de busca de profissionais (Angular)          | 3h    | Gabriel     | ⏳     |
| 11 | Tela do perfil público do profissional (Angular)  | 2h    | Gabriel     | ⏳     |
| 12 | Tabelas de pedidos e mensagens (C# + MariaDB)     | 2h    | Marco       | ⏳     |
| 13 | Rotas de conversa e proposta, com a taxa (C#)     | 3h    | Marco       | ⏳     |
| 14 | Tela de negociação / chat do pedido (Angular)     | 3h    | Marco       | ⏳     |
| 15 | Pagamento simulado e reserva da data (C# + Angular) | 2h  | Gabriel     | ⏳     |
| 16 | Rota de conclusão e avaliação (C#)                | 2h    | Gabriel     | ⏳     |
| 17 | Tela de avaliação e nota média (Angular)          | 2h    | Gabriel     | ⏳     |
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
  (no Docker: `JWT_KEY` no `.env`). Sem chave válida a API não sobe.

## Pontos ainda em aberto (`[A VERIFICAR]` no planejamento)

- Nome oficial do app (provisório: **Chef Express**).
- Valores da taxa de serviço (percentual e mínimo de cada lado). A **regra** já está decidida, veja abaixo.
- Lista definitiva de habilidades (a atual está em `SkillConfiguration.cs`).
- Granularidade do filtro de local (cidade/UF já existe; bairro está como campo opcional).

## Decisões registradas

### Taxa de serviço (decidida em 29/11/2026)

A taxa é **dividida entre cliente e profissional**, e cada lado paga `máximo(mínimo, percentual × valor do serviço)`:

- o **cliente** paga a sua parte **por cima** do valor do serviço;
- o **profissional** tem a sua parte **descontada** do que recebe;
- a taxa depende do **valor do pedido**, não do tipo de evento (por tipo seria fácil de burlar e criaria "saltos" de preço);
- os 4 números (percentual e mínimo de cada lado) ficam na **configuração**, sem mudar código;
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

