# Uso de IA no desenvolvimento do C3 — MVP

Registro exigido pela seção 11 do edital.

| Campo | Informação |
| --- | --- |
| Data | 02/12/2026 a 03/12/2026 |
| Integrante | Lucas Nunes Ferreira |
| Ferramenta | Claude (Anthropic), em conversa com acesso ao repositório |
| Entrega | C3 — MVP (código, testes, eval, deploy e documentação) |

## Prompts utilizados

Prompt inicial, com o edital do Projeto Integrador IV anexado:

> "Claude, preciso de ajuda! Esse arquivo contém 3 trabalhos que preciso entregar. Entreguei o C1, não entreguei o C2. Porém agora quero entregar o C3. A minha entrega do C1 está nesse repositório aqui https://github.com/lucass027/Fregues. Me ajude a entregar o C3."

Decisões tomadas por mim nas perguntas feitas pela IA antes de começar:

- manter o backend em C# (.NET), como no relatório do C1;
- fazer o C3 sozinho, com os commits no meu nome;
- priorizar o núcleo (chat por texto com tool calling, carrinho, confirmação, painel, testes e eval de cerca de 50 casos), deixando áudio e Prompt Guard para depois.

## O que a IA gerou

| Parte | Arquivos | Como validei |
| --- | --- | --- |
| Catálogo simulado e políticas da loja | `data/seed/` | Revisão dos produtos, preços e bairros |
| Regras de negócio | `src/backend/Fregues.Domain/` | 68 testes unitários |
| Agente com tool calling e prompt de sistema | `src/backend/Fregues.Agent/` | 18 testes com LLM roteirizado |
| API, banco e cliente do Groq | `src/backend/Fregues.Api/`, `src/backend/Fregues.Infrastructure/` | 21 testes de integração e teste manual com o modo simulado |
| Frontend (chat e painel) | `src/frontend/` | 9 testes com Vitest e conferência visual |
| Eval com 61 casos | `eval/` | Execução no modo simulado (linha de base) e com o Groq |
| Deploy e CI | `Dockerfile`, `render.yaml`, `.github/workflows/ci.yml` | Publicação no Render |
| Documentação | `README.md`, `docs/` | Leitura e ajustes |

## O que eu revisei e decidi

- [x] As decisões de arquitetura estão registradas em `docs/decisoes/`, com os desvios em relação ao C1 e o motivo de cada um.
- [ ] Revisei o código gerado e consigo explicar cada parte no vídeo.
- [ ] Rodei o eval com a minha chave do Groq e conferi a amostra de revisão manual do relatório.
- [ ] Fiz o teste com usuários e preenchi a análise de impacto com os dados reais.

Registre aqui o que você mudar depois de revisar o código e os próximos prompts que usar.

## 03/12/2026 — correção após o primeiro teste real

Prompt usado, depois de testar o deploy:

> "Fiz esse prompt aqui [...] Porém eu não queria que ele cadastrasse 2 de 1 kg se eu nem falei se eu queria de 1 kg ou de 5 kg."

No teste, a IA mostrou Camil 1 kg e Camil 5 kg e, quando respondi "quero o camil", adicionou o de 1 kg sem perguntar o tamanho. Também usou negrito com asteriscos, que apareciam crus na tela.

O que mudou:

- regra 3 do prompt de sistema: só adiciona quando marca e tamanho estão definidos; se a resposta ainda servir para mais de uma opção, pergunta de novo;
- regra 1: sem negrito nem asteriscos; o chat também passou a mostrar `**texto**` como negrito, por segurança;
- novo caso `ambiguo-04` no eval, reproduzindo a conversa, e novo teste do frontend para o negrito.
