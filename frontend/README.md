# Front-end — Angular

Angular 22 (standalone, zoneless, signals) + Angular Material 3 com tema próprio. SPA sem SSR.

## Rodar

```bash
npm install
npm start                    # http://localhost:4200 (precisa da API em localhost:5094)
npx ng test --watch=false    # testes (Vitest)
npx ng build                 # build de produção em dist/
npx prettier --write src      # formatação (o CI roda --check)
```

O navegador chama a API no mesmo endereço (`/api/...`):

- `npm start`: o `proxy.conf.json` repassa `/api` para `http://localhost:5094`;
- Docker: o `nginx.conf` repassa `/api` para o serviço `api`.

Assim não há CORS no caminho. Para apontar para outro host, mude `apiUrl` em `src/environments/environment.ts`.

> Evite clonar o repositório em pastas com `#` no caminho (ex.: `C#`): o Vite, usado por `ng serve` e `ng test`,
> não funciona nelas.

## Estrutura

```
src/app/
  core/
    api/        erros da API (ProblemDetails → mensagens e erros por campo)
    auth/       sessão JWT (AuthService), interceptor, guards e navegação pós-login (homeFor, safeRedirect)
    config/     nome do app (brand.ts) e lista de UFs
    dates/      dias da agenda ("yyyy-MM-dd") ↔ Date local, sem deslocar o fuso
    professionals/  cliente da API de busca/perfil e os filtros na URL (search-filters.ts)
    locale/     pt-BR: datas, moeda R$, datepicker
  layout/       cabeçalho e rodapé
  features/     uma pasta por tela (home, auth/login, auth/register, ...)
  shared/       componentes reutilizáveis (marca, página "em construção", campo de dinheiro `appMoneyInput`)
src/styles.scss         tema Material + tokens globais (espaçamento, raio, sombras)
src/styles/_theme-colors.scss   paletas geradas (não editar à mão)
```

## Identidade visual

Direção: **calor** (terracota, creme, sálvia, açafrão) e **precisão** (linhas finas, grade, números tabulares).

| Papel      | Semente   | Uso                                          |
|------------|-----------|----------------------------------------------|
| Primária   | `#B5532F` | Terracota: ações principais, links, destaques |
| Secundária | `#6B7F5E` | Sálvia: confirmações, regras atendidas        |
| Terciária  | `#B8892E` | Açafrão: avisos, futuras estrelas de avaliação |
| Neutra     | `#857C73` | Superfícies creme e texto carvão              |

- Tipografia: **Fraunces** (títulos) + **Inter** (interface e texto).
- Ícones: Material Symbols (`<mat-icon>nome</mat-icon>`).
- Use as variáveis do Material (`var(--mat-sys-primary)`, `var(--mat-sys-surface-container)`, ...) e os tokens de
  `styles.scss` (`--space-*`, `--radius-*`, `--hairline`, classes `.container`, `.section`, `.panel`, `.eyebrow`).
  Nada de cores fixas nos componentes.
- Para mudar as cores: gere de novo as paletas com
  `npx ng generate @angular/material:theme-color --primary-color "#..." ... --directory src/styles`
  e mova o arquivo para `src/styles/_theme-colors.scss`.

## Sessão (login)

- O token e o usuário ficam no `localStorage` (`chefexpress.session`); ao abrir o app, `GET /api/auth/me` confirma a sessão.
- O interceptor envia `Authorization: Bearer` só para `/api/...`. Um 401 encerra a sessão e leva ao login
  (`/entrar?redirect=...&sessao=expirada`).
- Rotas: `authGuard` (logado), `guestGuard` (só deslogado), `roleGuard('Professional')`.
- Após o login: Profissional → `/meu-perfil`, Cliente → `/buscar` (ou o `redirect` pedido).

## Telas

| Rota                 | Tela                         | Estado                 |
|----------------------|------------------------------|------------------------|
| `/`                  | Início                       | ✅                     |
| `/entrar`            | Login                        | ✅ (tarefa 5)          |
| `/cadastro`          | Cadastro (Cliente/Profissional, `?perfil=profissional`) | ✅ (tarefa 5) |
| `/buscar`            | Busca com filtros (na URL: `habilidade`, `data`, `uf`, `cidade`, `precoMax`, `lat`/`lon`/`raio`, `pagina`) | ✅ (tarefa 10) |
| `/profissionais/:id` | Perfil público com calendário de dias livres (`?data=` pré-seleciona) | ✅ (tarefa 11) |
| `/pedidos/novo`      | Novo pedido (`?profissional=&data=`, só cliente) | em construção (12–14) |
| `/meu-perfil`        | Meu perfil e agenda          | em construção (6–8)    |
| `/pedidos`           | Pedidos, chat e proposta     | em construção (12–17)  |

As telas em construção usam `PlaceholderPage` (definida em `app.routes.ts`): troque o `...placeholder({...})` pelo
`loadComponent` da tela real.
