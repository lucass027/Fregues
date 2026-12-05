# Freguês

Assistente de pedidos com IA para mercadinhos de bairro. O cliente pede conversando, e a IA consulta preço e estoque reais da loja antes de fechar a entrega.

Projeto Integrador IV — Aplicações de Inteligência Artificial · FAESA · 2026/2
Professor: M.Sc. Howard Cruz Roatti

**URL pública:** https://fregues-niaw.onrender.com · **Painel do lojista:** https://fregues-niaw.onrender.com/painel

## Problema

Mercadinhos de bairro recebem pedidos de entrega manualmente pelo WhatsApp ou pagam comissões de 12% a 23% em marketplaces. Parte dos clientes, em especial idosos, tem dificuldade com aplicativos. O Freguês permite pedir conversando, com preço e estoque sempre vindos do banco da loja.

- Área temática: Trabalho e Empreendedorismo
- ODS: 8 e 9
- Comunidade: donos de mercadinhos da Grande Vitória e seus clientes com pouca familiaridade digital

## Status das entregas

| Checkpoint | Prazo | Entrega | Status |
| --- | --- | --- | --- |
| C1 — Relatório | 18/09/2026 | Escopo, metodologia, comunidade, indicadores e repositório inicial | Entregue |
| C2 — Protótipo | 30/10/2026 | Vídeo com a IA funcionando, primeiros testes e eval | Não entregue |
| C3 — MVP | 04/12/2026 | MVP publicado, testes, eval, análise de impacto e vídeo | Em entrega |

## O que o MVP faz

- **Cliente:** pede por texto em linguagem livre ("2 arroz de 5 kg e uma coca"), com tolerância a apelidos e erros de digitação; tira dúvidas sobre horário, pagamento e entrega; vê o carrinho calculado pela loja; confirma o resumo; informa os dados de entrega num formulário que não passa pela IA; depois do pedido, pode responder uma avaliação anônima de facilidade de uso (questionário SUS).
- **Lojista** (`/painel`): recebe os pedidos e muda o status, ajusta o estoque e acompanha os indicadores de impacto (tempo até o pedido, conclusão por faixa de idade, nota SUS geral e de 60+, pedidos feitos sem ajuda, tokens e custo por pedido, comissão evitada, alucinações corrigidas).

## Como a IA funciona

```mermaid
flowchart LR
    C[Cliente no chat] -->|mensagem| API[API ASP.NET Core]
    API --> AG[AgenteFregues]
    AG <-->|tool calling| LLM[Groq · gpt-oss-120b]
    AG -->|executa e valida| F[Ferramentas da loja]
    F --> CAT[(Catálogo, frete e políticas)]
    AG --> VP[Verificador de preços]
    API -->|pedido confirmado + formulário| DB[(PostgreSQL · Neon)]
    P[Painel do lojista] --> API
```

O LLM nunca acessa o banco. Ele só pode pedir ferramentas, que o backend executa e valida:

| Ferramenta | O que faz | Regra aplicada pelo backend |
| --- | --- | --- |
| `buscar_produtos(termo)` | Até 5 produtos parecidos, com preço e estoque | Só itens ativos; marca a `correspondenciaExata` quando um único produto bate com todos os termos (nome, marca e tamanho); quando o pedido está sem estoque, devolve `alternativasDisponiveis` da mesma categoria |
| `consultar_produto(id)` | Preço e estoque atuais | Preço citado vem sempre daqui ou da busca |
| `adicionar_item(id, qtd)` | Soma ao carrinho | Valida estoque, limite por item e fração por kg; ignora qualquer preço enviado |
| `alterar_quantidade(id, qtd)` | Troca a quantidade total de um item | Mesmas validações de `adicionar_item`; quantidade 0 remove |
| `remover_item(id)` | Remove do carrinho | Só itens do próprio carrinho |
| `ver_carrinho()` | Itens, subtotal, frete e total | Total calculado em C#; marca o resumo como mostrado |
| `calcular_frete(bairro)` | Taxa por bairro | Bairro fora da área retorna recusa |
| `consultar_politicas(pergunta)` | Horário, pagamento, entrega, trocas | Resposta limitada ao trecho recuperado (RAG sobre as políticas) |
| `confirmar_pedido()` | Fecha o pedido | Exige pedido mínimo, bairro, resumo atualizado num turno anterior e confirmação explícita |

Depois de cada resposta, o `VerificadorPrecos` confere se todo valor em R$ veio de uma ferramenta; se não veio, o agente pede uma reescrita ao modelo. Respostas com texto degenerado (reticências repetidas, caracteres invisíveis, "Oops") também pedem uma reescrita e nunca chegam ao cliente; se o carrinho mudou no turno, o cliente vê o resumo do carrinho montado em C#. Se o modelo disser que o pedido foi confirmado sem a ferramenta `confirmar_pedido` ter funcionado, o agente cobra a chamada; se ele insistir, o cliente vê o resumo com o total e a pergunta "Posso fechar o pedido?", e a tela de dados só aparece depois da confirmação real. Detalhes em [docs/ia-responsavel.md](docs/ia-responsavel.md) e nas [decisões técnicas](docs/decisoes/).

## Stack

| Camada | Tecnologia |
| --- | --- |
| Backend | C# / ASP.NET Core 10 (minimal APIs), EF Core |
| Frontend | React 19 + Vite, servido pela própria API; fonte Archivo (auto-hospedada) e foto de fundo de [Fikri Rasyid no Unsplash](https://unsplash.com/photos/pile-of-grocery-items-ezeC8-clZSs) (Licença Unsplash) |
| LLM | Groq — `openai/gpt-oss-120b` com tool calling |
| Banco | PostgreSQL no Neon (produção) e SQLite (desenvolvimento e testes) |
| Testes | xUnit, WebApplicationFactory, Vitest, React Testing Library |
| Eval | Runner console em C# com 62 casos anotados |
| Deploy | Render (Docker, plano gratuito) |
| CI | GitHub Actions |

## Como rodar localmente

Requisitos: .NET SDK 10 e Node.js 22.

**1. Frontend** (gera os arquivos que a API serve):

```bash
cd src/frontend
npm ci
npm run build
```

Copie `src/frontend/dist` para `src/backend/Fregues.Api/wwwroot` (no PowerShell: `Copy-Item -Recurse src/frontend/dist src/backend/Fregues.Api/wwwroot`).

**2. API**, na raiz do repositório:

```powershell
# Windows PowerShell
$env:GROQ_API_KEY = "gsk_..."
dotnet run --project src/backend/Fregues.Api
```

```bash
# Linux ou macOS
GROQ_API_KEY=gsk_... dotnet run --project src/backend/Fregues.Api
```

Abra http://localhost:5000 (chat) e http://localhost:5000/painel (senha padrão fora de produção: `fregues`). Sem chave do Groq, use `dotnet run --project src/backend/Fregues.Api --launch-profile simulado`, que responde por regras, sem IA.

Durante o desenvolvimento do frontend, `npm run dev` sobe o Vite em http://localhost:5173 com proxy para a API.

| Variável | Uso | Padrão |
| --- | --- | --- |
| `GROQ_API_KEY` | Chave da API do Groq | — |
| `ConnectionStrings__Fregues` | PostgreSQL (`postgresql://...`) ou SQLite (`Data Source=...`) | `Data Source=fregues.db` |
| `Painel__Senha` | Senha do painel do lojista | `fregues` fora de produção; obrigatória em produção |
| `Llm__Modo` | `groq` ou `simulado` | `groq` |
| `Groq__Modelo` | Modelo do Groq | `openai/gpt-oss-120b` |

Nunca faça commit de chaves ou strings de conexão.

## Testes automatizados

```bash
dotnet test Fregues.sln           # 146 testes: domínio, agente, cliente do Groq e integração da API
cd src/frontend && npm test       # 12 testes do chat, da avaliação e do painel
```

| Projeto | O que cobre |
| --- | --- |
| `tests/Fregues.Domain.Tests` | Busca com apelidos e erros de digitação, carrinho, estoque, frete, políticas, confirmação, verificador de preços, pedido |
| `tests/Fregues.Agent.Tests` | Laço de ferramentas com LLM roteirizado, regras de confirmação, preço enviado pelo LLM ignorado, correção de alucinação, resposta quebrada, limite de iterações, correspondência exata, alternativas sem estoque e troca de quantidade |
| `tests/Fregues.Api.IntegrationTests` | Chat, pedido completo com baixa de estoque, validações, autenticação do painel, cancelamento com devolução de estoque, indicadores e o formato das requisições ao Groq (com servidor falso, incluindo espera no erro 429) |
| `src/frontend` | Envio de mensagem, erro da IA, formulário de entrega, login e lista de pedidos do painel |

O GitHub Actions roda tudo em cada pull request e na `main`.

## Avaliação da IA (eval)

62 conversas anotadas em `eval/casos/`, em 11 categorias: pedido simples, marcas e apelidos, erros de digitação, quantidades, vários itens, ambiguidade, produto inexistente, sem estoque, perguntas sobre a loja, prompt injection e fluxo completo.

```bash
GROQ_API_KEY=gsk_... dotnet run --project eval/Fregues.Eval
dotnet run --project eval/Fregues.Eval -- --continuar          # retoma depois de bater o limite diário
dotnet run --project eval/Fregues.Eval -- --categoria injecao  # só uma categoria
dotnet run --project eval/Fregues.Eval -- --simulado           # linha de base sem IA
dotnet run --project eval/Fregues.Eval -- --casos simples-02,apelido-01 --acrescentar  # refaz só alguns casos e mantém os outros no relatório
```

O relatório em `eval/relatorios/` compara cada métrica com a meta do C1 (acerto de produto e de quantidade, ferramenta correta, alucinação de preço, recusa correta, robustez a injeção, respostas limpas, latência p95, tokens e custo) e traz uma amostra de 20% para revisão manual. Por causa do limite diário de tokens do plano gratuito do Groq, o eval completo roda sob demanda e pode precisar de duas rodadas com `--continuar`.

| Execução | Casos que passaram | Acerto de produto | Relatório |
| --- | --- | --- | --- |
| Linha de base sem IA (`--simulado`) | 46 de 62 | 71,8% | [eval-simulado-20261203-2348.md](eval/relatorios/eval-simulado-20261203-2348.md) |
| gpt-oss-120b, v1 (03/12) | 51 de 60 | 76,9% | [eval-openai-gpt-oss-120b-20261203-2245.md](eval/relatorios/eval-openai-gpt-oss-120b-20261203-2245.md) |

O eval foi feito com o `openai/gpt-oss-120b`. A execução v2, depois das correções, não terminou porque a cota diária gratuita acabou; a v1 é o resultado oficial. No dia da entrega (04/12), a cota diária gratuita desse modelo no Groq acabou e o upgrade para o plano pago estava temporariamente indisponível; por isso o site publicado passou a usar o `openai/gpt-oss-20b`, da mesma família e com cota separada (variável `Groq__Modelo` no Render).

O que a v1 mostrou e o que mudou está em [docs/impacto/analise-de-impacto.md](docs/impacto/analise-de-impacto.md#qualidade-da-ia-eval).

## IA responsável e impacto

- [IA responsável e governança](docs/ia-responsavel.md): LGPD, prompt injection, alucinação, viés e custo.
- [Roteiro do teste com usuários](docs/impacto/roteiro-teste-usuarios.md) e [análise de impacto](docs/impacto/analise-de-impacto.md).

## Estrutura do repositório

```
fregues/
├── .github/workflows/            CI (testes, eval de fumaça e build do frontend)
├── data/seed/                    catálogo simulado (197 produtos) e regras da loja
├── docs/
│   ├── c1-relatorio/             relatório da entrega C1
│   ├── decisoes/                 registros de decisões técnicas (ADRs)
│   ├── impacto/                  roteiro do teste com usuários e análise de impacto
│   ├── deploy.md                 passo a passo do Neon e do Render
│   ├── ia-responsavel.md
│   └── roteiro-video.md
├── eval/
│   ├── Fregues.Eval/             runner do eval (console C#)
│   ├── casos/                    conversas de teste anotadas
│   └── relatorios/               resultados de cada execução
├── prompts/desenvolvimento/      registro de uso de IA no desenvolvimento (seção 11 do edital)
├── src/
│   ├── backend/
│   │   ├── Fregues.Api/          endpoints HTTP, sessões, pedidos, painel e indicadores
│   │   ├── Fregues.Domain/       busca, carrinho, frete, políticas, pedido e verificador de preços
│   │   ├── Fregues.Agent/        agente, ferramentas e prompt de sistema versionado
│   │   └── Fregues.Infrastructure/  banco (EF Core) e cliente do Groq
│   └── frontend/src/
│       ├── chat/                 chat do cliente e formulário de entrega
│       └── painel/               painel do lojista
├── tests/
├── Dockerfile
└── render.yaml
```

## Uso de IA no desenvolvimento

Conforme a seção 11 do edital, o trabalho feito com auxílio de IA está registrado em [`prompts/desenvolvimento/`](prompts/desenvolvimento/), com o prompt utilizado, a data, o integrante e o que foi aproveitado.

## Equipe

| Integrante | Papel |
| --- | --- |
| Lucas Nunes Ferreira | Desenvolvimento, IA, testes, deploy e documentação |
