# ADR 003 — API e frontend no mesmo serviço do Render

Data: 02/12/2026 · Status: aceita

## Contexto

O C1 previa a API em Docker e o frontend como site estático, em dois serviços do Render.

## Decisão

Um único `Dockerfile` compila o React e publica os arquivos em `wwwroot` da API ASP.NET Core, que também responde `index.html` para as rotas do frontend (`/` e `/painel`).

## Consequências

- Uma URL pública só, sem CORS e sem configurar o endereço da API no frontend.
- O plano gratuito do Render hiberna o serviço depois de 15 minutos sem acesso; a primeira visita seguinte demora cerca de um minuto. Antes de demonstrar ou testar com usuários, abra a URL uma vez.
- O banco continua no Neon (PostgreSQL gratuito), porque o disco do Render gratuito é apagado a cada deploy.
