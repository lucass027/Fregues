# ADR 004 — Regras críticas validadas no backend, não no prompt

Data: 02/12/2026 · Status: aceita

## Contexto

O maior risco do Freguês é a IA inventar preço ou fechar um pedido errado. Instruções no prompt reduzem o risco, mas não garantem nada: o modelo pode errar ou ser manipulado por prompt injection.

## Decisão

As regras que não podem falhar ficam no código:

1. **Preço e estoque:** as ferramentas não recebem preço. `adicionar_item` usa o preço do catálogo e valida estoque, limite por item (30 unidades ou 10 kg) e fração para produtos por quilo.
2. **Confirmação:** `confirmar_pedido` só funciona se o carrinho não estiver vazio, atingir o pedido mínimo, tiver bairro de entrega, o resumo atualizado (`ver_carrinho`) tiver sido mostrado num turno anterior e a última mensagem do cliente for uma confirmação explícita.
3. **Dados pessoais fora do LLM:** nome, telefone e endereço são pedidos num formulário depois da confirmação e vão direto para a API, sem passar pelo modelo.
4. **Valores sem origem:** `VerificadorPrecos` compara todo `R$` da resposta com os valores devolvidos pelas ferramentas. Se aparecer valor sem origem, o agente pede uma reescrita ao modelo uma vez e registra o caso nas métricas.
5. **No pedido:** a API confere de novo estoque e preço no banco, dentro de uma trava, antes de gravar e baixar o estoque.

## Consequências

- Os testes do agente cobrem essas regras com um LLM roteirizado, inclusive tentativas de enviar preço ou chamar ferramentas inexistentes.
- O eval mede se as regras seguraram (preço divergente, robustez a injeção).
