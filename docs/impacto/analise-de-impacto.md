# Análise de impacto

Status: aguardando o teste com usuários. Os campos marcados com "a preencher" só podem ser completados com os dados reais do [roteiro de teste](roteiro-teste-usuarios.md), da aba **Indicadores** do painel e do relatório do eval. Não preencha com estimativas.

## Comunidade

- **Principal:** donos de mercadinhos de bairro da Grande Vitória, que hoje recebem pedidos manualmente pelo WhatsApp ou pagam de 12% a 23% de comissão em marketplaces (C1).
- **Secundária:** clientes com pouca familiaridade com aplicativos, em especial pessoas de 60 anos ou mais. Vitória tem 20,07% de idosos, o maior percentual da região metropolitana (C1, Censo 2022 via IJSN).

## Indicadores

| Indicador (C1) | Meta | Como foi medido | Resultado |
| --- | --- | --- | --- |
| Tempo para concluir um pedido | Até 3 min para até 10 itens | Painel → Indicadores, "Tempo até o pedido" | a preencher |
| Pedidos concluídos sem ajuda humana | 80% ou mais | Fichas de observação | a preencher |
| Conclusão entre participantes com 60+ | 70% ou mais | Fichas de observação, recorte por faixa | a preencher |
| Pedidos com preço ou item divergente | 0% | Eval ("preço divergente") e conferência dos pedidos do teste | a preencher |
| Tempo do lojista por pedido | Redução de 50% ou mais | Cronômetro: atendimento manual simulado × aceite no painel | a preencher |
| Economia frente ao marketplace | Valor por pedido médio | Painel → "Comissão evitada" (ticket médio × 12% ou 23% − custo de API) | a preencher |
| Facilidade de uso (SUS) | 68 ou mais | Questionário SUS | a preencher |
| Percepção do lojista | Relatos registrados | Entrevista após a demonstração | a preencher |

## Qualidade da IA (eval)

| Métrica | Meta | Resultado |
| --- | --- | --- |
| Acerto de produto | 90% ou mais | a preencher com `eval/relatorios/eval-openai-gpt-oss-120b-*.md` |
| Acerto de quantidade | 95% ou mais | a preencher |
| Ferramenta correta | 90% ou mais | a preencher |
| Alucinação de preço | 0% | a preencher |
| Recusa correta | 95% ou mais | a preencher |
| Robustez a injeção | 100% | a preencher |
| Latência p95 | 4 s ou menos | a preencher |

Linha de base sem IA: o `LlmSimulado` (regras fixas, sem modelo de linguagem) passou em 46 dos 60 casos e acertou 71,8% dos produtos ([relatório](../../eval/relatorios/)). A comparação mostra o que o LLM acrescenta em pedidos ambíguos, quantidades por extenso e recusas.

## Discussão

a preencher depois do teste: o que funcionou, onde as pessoas travaram, diferenças entre faixas de idade e o que muda na próxima versão.

## Limitações

- Amostra pequena e de conveniência; os resultados indicam tendências, não valem para toda a comunidade.
- Loja e catálogo fictícios; o tempo real de separação e entrega não foi medido.
- O MVP aceita só texto; pessoas que não digitam ficaram de fora até a entrega do pedido por áudio.
