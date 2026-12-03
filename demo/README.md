# Roteiro da apresentação (Playwright)

O script usa o Chef Express sozinho em duas janelas, **Carla (cliente) à esquerda** e **Ana (chef) à direita**,
enquanto a dupla narra. **Cada passo espera um Enter** no terminal (`q` + Enter sai). As duas janelas são contextos
separados (como duas janelas anônimas), então uma não derruba o login da outra.

## Antes de começar

1. MariaDB, API (`dotnet run` em Development) e front (`npm start` em `frontend/`) rodando.
2. Dados limpos: o roteiro usa o **pedido pago de hoje** do seed (Carla e Ana) e um período livre da Ana.
   Para garantir, recrie o banco antes de apresentar (`DROP DATABASE chefexpress;` + `CREATE DATABASE chefexpress;`,
   ou `docker compose down -v`) e suba a API de novo. O script confere tudo antes de abrir as janelas e avisa o que falta.
3. Primeira vez nesta máquina: `npm install` e `npx playwright install chromium` aqui na pasta `demo/`.

## Rodar

```bash
cd demo
npm run demo          # Enter avança
npm run demo:video    # o mesmo, gravando; no fim junta as duas janelas num .mp4 em videos/ (precisa do ffmpeg)
```

Tela diferente de 1920×1080: `DEMO_SCREEN=1366x768 npm run demo` (cada janela ocupa metade).

## Os 13 passos

1. Início: identidade visual e o hero "dois lados da mesma moeda"
2. Busca com cidade e período do dia
3. Cards: etiquetas que abrem, fotos e notas
4. Perfil público da Ana: avaliações e calendário
5. Carla escolhe um dia; sem login, o site pede pra entrar e volta pro pedido
6. O pedido: período, tipo e "Leva tudo"
7. Ana entra (outra janela), abre o pedido e responde na conversa
8. Proposta por hora: horas × valor da hora + ingredientes, com a prévia
9. Carla aceita e paga (pagamento simulado)
10. O período pago some da busca
11. Pedido de hoje: Ana marca como realizado
12. Carla confirma e avalia com 5 estrelas
13. A nota da Ana sobe na hora (4,7 → 4,8)

O roteiro muda os dados (cria e paga um pedido, conclui e avalia o de hoje). Para repetir no mesmo dia, recrie o banco.

**Plano B:** grave o roteiro na véspera com `npm run demo:video` (fica em `videos/`, fora do git). Se algo falhar ao
vivo, toque o vídeo e narre por cima.
