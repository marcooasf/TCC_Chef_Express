# Fotos da página inicial

A página inicial (`features/home/hero-duo`) usa duas fotos, "dois lados da mesma moeda".
Ambas do Unsplash (Unsplash License: uso livre, sem atribuição obrigatória):

| Arquivo         | Foto |
|-----------------|------|
| `home-cook.jpg` | Avó, mãe e filha fazendo massa em casa (Vitaly Gariev) — https://unsplash.com/photos/Gg7rNp_xVEY |
| `pro-chef.jpg`  | Chef apresentando um prato (Tommaso Ubezio) — https://unsplash.com/photos/6jVutqtcgQs |

Reduzidas para no máximo 1400 px, JPEG qualidade 80 (`magick ... -resize '1400x1400>' -strip -quality 80`).
O enquadramento de cada uma é ajustado por `--photo-focus` em `hero-duo.scss`.
Se um arquivo faltar, a página mostra um fundo ilustrado no lugar da foto.
