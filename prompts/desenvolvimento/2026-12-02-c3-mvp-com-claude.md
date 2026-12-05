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
| Regras de negócio | `src/backend/Fregues.Domain/` | 83 testes unitários |
| Agente com tool calling e prompt de sistema | `src/backend/Fregues.Agent/` | 31 testes com LLM roteirizado |
| API, banco e cliente do Groq | `src/backend/Fregues.Api/`, `src/backend/Fregues.Infrastructure/` | 21 testes de integração e teste manual com o modo simulado |
| Frontend (chat e painel) | `src/frontend/` | 12 testes com Vitest e conferência visual |
| Eval com 62 casos | `eval/` | Execução no modo simulado (linha de base) e com o Groq |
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

## 03/12/2026 — correções a partir do eval v1

Prompt usado, enviando os arquivos gerados pelo eval com o Groq:

> "Aqui estão os arquivos pelo eval"

O eval v1 com o gpt-oss-120b passou em 51 de 60 casos. A análise das falhas e as correções estão em `docs/impacto/analise-de-impacto.md`. Em resumo:

- `buscar_produtos` devolve `correspondenciaExata` e `alternativasDisponiveis`; o prompt manda adicionar direto quando o pedido é inequívoco e sugerir só alternativas que vieram da ferramenta;
- nova ferramenta `alterar_quantidade` e regra 12 do prompt (agir no mesmo turno, sem prometer);
- temperatura 1,0, limite de 12 chamadas por turno, detector de resposta quebrada com reescrita e resumo do carrinho em C# como último recurso;
- o eval ganhou a verificação "resposta limpa" e o texto da correção de preços no relatório ficou mais preciso;
- 25 testes novos (132 no backend).

Falta rodar o eval v2 e preencher a coluna correspondente.

## 03/12/2026 — arroz só em 1 kg

Prompt usado, depois de testar de novo no deploy:

> "Ele só disse que tem duas marcas de 1 kg. Porém não dá mais de uma opção de gramatura diferente."

A busca por "sacos de arroz" não devolvia nada, porque "sacos" contava como termo obrigatório. Sem resultado, o modelo seguia por conta própria e mostrava só parte das opções.

O que mudou:

- "saco", "pote", "fardo", "bandeja" e variações viraram palavras vazias na busca, como já eram "pacote" e "caixa";
- quando mais de um produto serve, `buscar_produtos` devolve um aviso que lista as marcas e os tamanhos disponíveis;
- regra 3 do prompt: não acrescentar à busca marca ou tamanho que o cliente não disse, e mostrar todas as marcas e tamanhos que vieram;
- o eval ganhou a verificação "resposta completa" (todos os termos, não só um) e o caso `ambiguo-05`; o `ambiguo-04` passou a exigir 1 kg e 5 kg na resposta.

## 03/12/2026 — nova aparência e nome da loja

Prompt usado:

> "Tem como você melhorar o HTML da página e trocar o nome de \"Mercado Bom Preço\" para só \"Mercado\", porém com uma imagem de mercado no fundo bem profissional?"

O que mudou:

- a loja passou a se chamar "Mercado" (`data/seed/loja.json`, título da página e testes);
- foto de corredor de supermercado ao fundo (Fikri Rasyid, Unsplash, carregada direto do CDN do Unsplash), com um véu verde-escuro para manter o contraste;
- nome da loja em letra condensada e pesada, como placa de fachada, com a fonte Archivo instalada pelo npm;
- total do carrinho em etiqueta amarela de preço; aviso de IA dentro do cartão da conversa;
- a conversa cabe na tela no computador, e no celular as sugestões viram uma linha que desliza para o lado;
- a rolagem automática passou a mexer só na lista de mensagens, sem empurrar a página.

## 03/12/2026 — questionário SUS dentro do site

Prompt usado, depois de decidir fazer o teste com usuários a distância:

> "Eu preciso criá-lo?" (sobre o questionário SUS), com a opção "Dentro do site" escolhida.

O que mudou:

- depois do pedido enviado, o site mostra as 10 frases do SUS, a pergunta "precisou de ajuda?" e um comentário opcional;
- `POST /api/pedidos/{id}/avaliacao` grava a avaliação na tabela `avaliacoes` (uma por pedido, só da própria conversa) e calcula a nota no backend (`QuestionarioSus`);
- a tabela é criada sozinha no banco que já existia no Neon, porque o `EnsureCreated` não cria tabelas novas;
- o painel mostra a nota SUS média, a de quem tem 60 anos ou mais, o percentual sem ajuda e o número de avaliações;
- 13 testes novos (domínio, integração e frontend) e roteiro de teste atualizado para o teste a distância.

## 04/12/2026 — "pedido confirmado" sem a tela de dados

Prompt usado, depois de testar no deploy:

> "Deu essa mensagem aqui no projeto: 'Pedido confirmado! Em breve a tela será exibida para você inserir seu nome, phone e endereço.' Mas não apareceu a tela."

A tela só aparece quando `confirmar_pedido` funciona. O modelo escreveu a confirmação sem a ferramenta ter funcionado: ou não chamou, ou a ferramenta recusou e ele ignorou o erro.

O que mudou:

- o agente detecta quando a resposta anuncia o pedido como confirmado sem a sessão estar confirmada, cobra a chamada da ferramenta uma vez e, se o modelo insistir, mostra o resumo com o total e pergunta "Posso fechar o pedido?";
- quando a resposta do modelo traz o total atual do carrinho, isso conta como resumo mostrado, mesmo sem `ver_carrinho`;
- frases como "sim, não quero mais nada" e "pode fechar, não falta nada" passaram a contar como confirmação (antes o "não" bloqueava);
- regra 7 do prompt reforçada;
- 11 testes novos.
