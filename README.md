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
- Percentual e regra da taxa de serviço.
- Lista definitiva de habilidades (a atual está em `SkillConfiguration.cs`).
- Granularidade do filtro de local (cidade/UF já existe; bairro está como campo opcional).
