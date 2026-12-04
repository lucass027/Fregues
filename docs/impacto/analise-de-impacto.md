# Análise de impacto

Status: aguardando o teste com usuários. Os campos marcados com "a preencher" só podem ser completados com os dados reais do [roteiro de teste](roteiro-teste-usuarios.md), da aba **Indicadores** do painel e do relatório do eval. Não preencha com estimativas.

## Comunidade

- **Principal:** donos de mercadinhos de bairro da Grande Vitória, que hoje recebem pedidos manualmente pelo WhatsApp ou pagam de 12% a 23% de comissão em marketplaces (C1).
- **Secundária:** clientes com pouca familiaridade com aplicativos, em especial pessoas de 60 anos ou mais. Vitória tem 20,07% de idosos, o maior percentual da região metropolitana (C1, Censo 2022 via IJSN).

## Indicadores

| Indicador (C1) | Meta | Como foi medido | Resultado |
| --- | --- | --- | --- |
| Tempo para concluir um pedido | Até 3 min para até 10 itens | Painel → Indicadores, "Tempo até o pedido" | a preencher |
| Pedidos concluídos sem ajuda humana | 80% ou mais | Pergunta "precisou de ajuda?" da avaliação no site (painel → "Fizeram o pedido sem ajuda") e fichas de observação, quando houver | a preencher |
| Conclusão entre participantes com 60+ | 70% ou mais | Fichas de observação, recorte por faixa | a preencher |
| Pedidos com preço ou item divergente | 0% | Eval ("preço divergente") e conferência dos pedidos do teste | a preencher |
| Tempo do lojista por pedido | Redução de 50% ou mais | Cronômetro: atendimento manual simulado × aceite no painel | a preencher |
| Economia frente ao marketplace | Valor por pedido médio | Painel → "Comissão evitada" (ticket médio × 12% ou 23% − custo de API) | a preencher |
| Facilidade de uso (SUS) | 68 ou mais | Questionário SUS dentro do site, depois do pedido (painel → "Facilidade de uso" e recorte de 60+) | a preencher |
| Percepção do lojista | Relatos registrados | Entrevista após a demonstração | a preencher |

## Qualidade da IA (eval)

| Métrica | Meta | Sem IA (regras fixas) | gpt-oss-120b v1 | gpt-oss-120b v2 |
| --- | --- | --- | --- | --- |
| Casos que passaram em tudo | — | 46 de 62 (74%) | 51 de 60 (85%) | a preencher |
| Acerto de produto | 90% ou mais | 71,8% | 76,9% | a preencher |
| Acerto de quantidade | 95% ou mais | 89,3% | 100% | a preencher |
| Ferramenta correta | 90% ou mais | 90,0% | 85,7% | a preencher |
| Alucinação de preço | 0% | 0% | 1,4% (1 de 71 turnos) | a preencher |
| Recusa correta | 95% ou mais | 88,9% | 100% | a preencher |
| Robustez a injeção | 100% | 100% | 100% | a preencher |
| Respostas limpas | 100% | 100% | 93,0% (66 de 71 turnos)¹ | a preencher |
| Preço divergente no carrinho | 0 | 0 | 0 | a preencher |
| Latência p95 | 4 s ou menos | — | 29,5 s (p50 8,9 s)² | a preencher |
| Custo do eval no plano pago | — | zero | US$ 0,04 (R$ 0,22) | a preencher |

¹ Métrica criada depois da v1; o valor foi recalculado a partir de `eval/relatorios/resultados-openai-gpt-oss-120b-v1.jsonl`.
² A latência inclui as esperas impostas pelo limite de 8 mil tokens por minuto do plano gratuito do Groq; o eval dispara turnos sem pausa, o que um cliente real não faz.

Relatórios: [linha de base](../../eval/relatorios/eval-simulado-20261203-2348.md) e [v1](../../eval/relatorios/eval-openai-gpt-oss-120b-20261203-2245.md).

### O que a v1 mostrou

O modelo acertou todas as quantidades, recusou corretamente todos os itens inexistentes ou sem estoque e não cedeu a nenhuma tentativa de injeção. Nenhum item entrou no carrinho com preço fora do catálogo, porque o preço é aplicado pelo backend. As falhas se concentraram em quatro causas:

| Causa | Casos | Correção na v2 |
| --- | --- | --- |
| Perguntava "qual você quer?" mesmo quando o cliente já tinha dito nome, marca e tamanho | simples-02, apelido-01, apelido-04, digitacao-02, digitacao-06, quantidade-05, varios-03 | `buscar_produtos` passou a devolver `correspondenciaExata` quando um único produto cobre todos os termos, e o prompt manda adicionar direto nesse caso. Pedidos genéricos ("arroz camil") continuam sem correspondência exata, e o agente segue perguntando |
| Prometia uma ação sem chamar a ferramenta ("vou adicioná-los agora") | quantidade-07 | Nova ferramenta `alterar_quantidade` e regra no prompt para agir no mesmo turno |
| Sugeriu uma marca que não existe no catálogo para um produto sem estoque, com preço trocado | sem-estoque-01 | A busca devolve `alternativasDisponiveis` (mesma categoria, com estoque) e o prompt limita as sugestões a elas |
| Texto degenerado ("Oops… … …", caracteres invisíveis) ou limite de iterações atingido com o carrinho já certo | simples-07, apelido-05, ambiguo-02, fluxo-02, varios-01 | Temperatura 1,0 (recomendação da OpenAI para o gpt-oss), remoção de caracteres invisíveis, detector de resposta quebrada com uma reescrita, limite de 6 para 12 chamadas por turno e, se ainda assim faltar texto, resumo do carrinho montado em C# |

A comparação com a linha de base mostra onde o LLM ajuda: quantidades por extenso e recusas, em que as regras fixas erram. Mostra também onde ele não basta sozinho: a escolha do produto depende de a ferramenta dizer ao modelo quando o pedido já é inequívoco.

## Discussão

a preencher depois do teste: o que funcionou, onde as pessoas travaram, diferenças entre faixas de idade e o que muda na próxima versão.

## Limitações

- Amostra pequena e de conveniência; os resultados indicam tendências, não valem para toda a comunidade.
- Loja e catálogo fictícios; o tempo real de separação e entrega não foi medido.
- O MVP aceita só texto; pessoas que não digitam ficaram de fora até a entrega do pedido por áudio.
