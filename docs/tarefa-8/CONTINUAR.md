# Tarefa 8: onde paramos

Resumo pra quem for continuar a tarefa 8 (tela "Meu perfil e agenda", Angular). Responsável: Marco.

## Situação em 03/12/2026

Os três passos estão prontos. Falta só o PR da `marco/tela-meu-perfil` pra main ser revisado e entrar.

- Branch: `marco/tela-meu-perfil`, criada a partir da main já com as tarefas 6 e 7 (PRs #9 e #10).
- Passo 1 feito: `MyProfileApi` e os modelos em `core/professionals`. Detalhes em `passo-1-api-e-modelos.md`.
- Passo 2 feito: a tela do perfil (`features/professionals/my-profile`), com erros por campo, avisos de busca e de mapa, e a rota `meu-perfil` apontando pra ela. Detalhes em `passo-2-tela-do-perfil.md`.
- Passo 3 feito: a agenda (`my-profile/agenda`), com calendário de hoje até 6 meses, períodos por dia e período reservado travado (reserva por período, veja `docs/reserva-por-periodo/plano.md`). Detalhes em `passo-3-agenda.md`.
- 52 testes passando no frontend, build de produção e Prettier ok.
- Conferido no navegador com a API e o banco de desenvolvimento.

## Decisões do grupo

- Página única, com o perfil em cima e a agenda embaixo.
- O perfil salva o formulário inteiro; a agenda salva dia por dia.
- Especialidades em chips.
- Dia novo na agenda vem sem período marcado.
- Dia todo reservado aparece cinza e riscado; dia com só parte reservada ganha um contorno, e o período reservado fica travado no painel.

## O que ficou pra depois

- Marcar vários dias de uma vez (já anotado na tarefa 7): a tela e a API fazem um dia por vez.
- Foto de perfil: a tela mostra só os dados de texto; o envio da foto ainda não tem rota.
- No Windows, rodar o Prettier com `--end-of-line auto`. Sem isso ele acusa todos os arquivos só por causa do fim de linha (CRLF na pasta, LF no Git). O CI, em Linux, não tem esse problema.

## Combinados do grupo

- Ir passo a passo: antes de mexer no código, mostrar o passo num .md comentado em português e esperar o ok.
- Nomes no código em inglês. Textos da tela em português natural, sem emojis nem travessões.
- Não apagar branches depois do merge (o professor vê o que cada um fez).
