# ADR 005 — Escopo do MVP no C3

Data: 02/12/2026 · Status: aceita

## Contexto

O C2 (protótipo) não foi entregue, e o C3 precisou ser construído entre 02/12 e 04/12/2026 por um integrante.

## Decisão

Entra no MVP: chat por texto com tool calling, busca tolerante a erros, carrinho, frete, políticas da loja, confirmação, formulário de entrega, painel do lojista (pedidos, estoque e indicadores), testes automatizados, eval com 62 casos e deploy.

Fica para depois:

| Item do C1 | Situação | Motivo |
| --- | --- | --- |
| Pedido por áudio (Whisper) | Não implementado | Prazo; o fluxo por texto foi priorizado |
| Llama Prompt Guard 2 | Não implementado | As regras do ADR 004 já impedem os efeitos de uma injeção; o classificador seria uma camada extra |
| Eval com 100 casos | 62 casos | Limite diário de tokens do plano gratuito do Groq |
| Catálogo com ~300 produtos | 197 produtos | Suficiente para as categorias de teste |
| Foto de lista escrita à mão | Não implementado | Já era opcional no C1 |
| Testcontainers | SQLite nos testes de integração | O PostgreSQL só é usado em produção, sem consultas específicas dele |

## Consequências

Pessoas que não conseguem digitar ainda dependem do WhatsApp da loja; o áudio é a próxima entrega planejada.
