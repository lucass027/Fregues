# ADR 002 — Cliente HTTP próprio para o Groq

Data: 02/12/2026 · Status: aceita

## Contexto

O C1 previa o SDK da OpenAI atrás de `IChatClient` (Microsoft.Extensions.AI). O agente precisa registrar cada chamada de ferramenta (para o eval e as métricas), enviar parâmetros específicos do `gpt-oss` (`reasoning_effort`, `include_reasoning`) e lidar com os limites do plano gratuito (429).

## Decisão

- A interface `ILlmClient` (`Fregues.Agent/Llm`) define a troca de mensagens no formato de tool calling da API compatível com a OpenAI.
- `GroqLlmClient` (`Fregues.Infrastructure/Groq`) chama `POST /chat/completions` com `HttpClient`, respeita o `retry-after` em respostas 429, repete erros 5xx e `tool_use_failed`, e lê o uso de tokens, inclusive os em cache.
- O laço de ferramentas fica no `AgenteFregues`, não no SDK, para registrar e validar cada chamada.

## Consequências

- Nos testes, o LLM é trocado por um `LlmRoteirizado`, sem chamar o Groq.
- `LlmSimulado` permite demonstrar o sistema e rodar o eval de fumaça no CI sem chave de API.
- Trocar de provedor compatível com a OpenAI exige só mudar `Groq:BaseUrl` e `Groq:Modelo`.
