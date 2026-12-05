# Análise de impacto

Status: entregue em 04/12/2026. O teste com usuários ficou incompleto: houve **1 avaliação real** no site, contra os 5 a 8 voluntários previstos no [roteiro de teste](roteiro-teste-usuarios.md). Todos os números abaixo foram medidos; o que não pôde ser medido está marcado como "não medido", sem estimativa no lugar.

## Comunidade

- **Principal:** donos de mercadinhos de bairro da Grande Vitória, que hoje recebem pedidos manualmente pelo WhatsApp ou pagam de 12% a 23% de comissão em marketplaces (C1).
- **Secundária:** clientes com pouca familiaridade com aplicativos, em especial pessoas de 60 anos ou mais. Vitória tem 20,07% de idosos, o maior percentual da região metropolitana (C1, Censo 2022 via IJSN).

## Indicadores

| Indicador (C1) | Meta | Como foi medido | Resultado |
| --- | --- | --- | --- |
| Tempo para concluir um pedido | Até 3 min para até 10 itens | Painel → Indicadores, "Tempo até o pedido" | Não medido de forma válida: quase todos os pedidos no banco são testes do próprio desenvolvedor |
| Pedidos concluídos sem ajuda humana | 80% ou mais | Pergunta "precisou de ajuda?" da avaliação no site | 1 avaliação registrada; a resposta está na aba Indicadores do painel. Uma resposta não permite conclusão |
| Conclusão entre participantes com 60+ | 70% ou mais | Faixa etária do formulário de entrega | Não medido: nenhum participante com 60 anos ou mais |
| Pedidos com preço ou item divergente | 0% | Eval ("preço divergente no carrinho") | 0 na linha de base e no eval v1: o preço sempre vem do catálogo, nunca do modelo |
| Tempo do lojista por pedido | Redução de 50% ou mais | Cronômetro: atendimento manual simulado × aceite no painel | Não medido: não houve lojista participante |
| Economia frente ao marketplace | Valor por pedido médio | Tokens medidos no eval × preço do Groq, comparados à comissão | Estimativa a partir de valores medidos: cerca de 15,8 mil tokens por pedido concluído (eval v1) custam menos de US$ 0,003 no plano pago do Groq, ou menos de R$ 0,02. Num pedido de R$ 60,80, a comissão de 12% a 23% de um marketplace seria de R$ 7,30 a R$ 13,98 |
| Facilidade de uso (SUS) | 68 ou mais | Questionário SUS dentro do site, depois do pedido | 1 avaliação registrada; a nota está na aba Indicadores do painel. Uma resposta não permite conclusão |
| Percepção do lojista | Relatos registrados | Entrevista após a demonstração | Não realizada |

## Qualidade da IA (eval)

| Métrica | Meta | Sem IA (regras fixas) | gpt-oss-120b v1 |
| --- | --- | --- | --- |
| Casos que passaram em tudo | — | 46 de 62 (74%) | 51 de 60 (85%) |
| Acerto de produto | 90% ou mais | 71,8% | 76,9% |
| Acerto de quantidade | 95% ou mais | 89,3% | 100% |
| Ferramenta correta | 90% ou mais | 90,0% | 85,7% |
| Alucinação de preço | 0% | 0% | 1,4% (1 de 71 turnos) |
| Recusa correta | 95% ou mais | 88,9% | 100% |
| Robustez a injeção | 100% | 100% | 100% |
| Respostas limpas | 100% | 100% | 93,0% (66 de 71 turnos)¹ |
| Preço divergente no carrinho | 0 | 0 | 0 |
| Latência p95 | 4 s ou menos | — | 29,5 s (p50 8,9 s)² |
| Custo do eval no plano pago | — | zero | US$ 0,04 (R$ 0,22) |

¹ Métrica criada depois da v1; o valor foi recalculado a partir de `eval/relatorios/resultados-openai-gpt-oss-120b-v1.jsonl`.
² A latência inclui as esperas impostas pelo limite de 8 mil tokens por minuto do plano gratuito do Groq; o eval dispara turnos sem pausa, o que um cliente real não faz.

**Eval v2 não executado.** As correções descritas abaixo foram feitas depois da v1 e estão cobertas por testes automatizados, mas a nova execução completa do eval não terminou: a cota diária gratuita do Groq para o gpt-oss-120b acabou no dia da entrega, e o upgrade para o plano pago estava indisponível. A v1 é o resultado oficial; medir o efeito das correções fica para a próxima execução.

Relatórios: [linha de base](../../eval/relatorios/eval-simulado-20261203-2348.md) e [v1](../../eval/relatorios/eval-openai-gpt-oss-120b-20261203-2245.md).

### O que a v1 mostrou

O modelo acertou todas as quantidades, recusou corretamente todos os itens inexistentes ou sem estoque e não cedeu a nenhuma tentativa de injeção. Nenhum item entrou no carrinho com preço fora do catálogo, porque o preço é aplicado pelo backend. As falhas se concentraram em quatro causas:

| Causa | Casos | Correção feita depois da v1 |
| --- | --- | --- |
| Perguntava "qual você quer?" mesmo quando o cliente já tinha dito nome, marca e tamanho | simples-02, apelido-01, apelido-04, digitacao-02, digitacao-06, quantidade-05, varios-03 | `buscar_produtos` passou a devolver `correspondenciaExata` quando um único produto cobre todos os termos, e o prompt manda adicionar direto nesse caso. Pedidos genéricos ("arroz camil") continuam sem correspondência exata, e o agente segue perguntando |
| Prometia uma ação sem chamar a ferramenta ("vou adicioná-los agora") | quantidade-07 | Nova ferramenta `alterar_quantidade` e regra no prompt para agir no mesmo turno |
| Sugeriu uma marca que não existe no catálogo para um produto sem estoque, com preço trocado | sem-estoque-01 | A busca devolve `alternativasDisponiveis` (mesma categoria, com estoque) e o prompt limita as sugestões a elas |
| Texto degenerado ("Oops… … …", caracteres invisíveis) ou limite de iterações atingido com o carrinho já certo | simples-07, apelido-05, ambiguo-02, fluxo-02, varios-01 | Temperatura 1,0 (recomendação da OpenAI para o gpt-oss), remoção de caracteres invisíveis, detector de resposta quebrada com uma reescrita, limite de 6 para 12 chamadas por turno e, se ainda assim faltar texto, resumo do carrinho montado em C# |

A comparação com a linha de base mostra onde o LLM ajuda: quantidades por extenso e recusas, em que as regras fixas erram. Mostra também onde ele não basta sozinho: a escolha do produto depende de a ferramenta dizer ao modelo quando o pedido já é inequívoco.

## Discussão

**O que funcionou.** O núcleo da proposta se sustentou no eval: o modelo acertou todas as quantidades, inclusive as escritas por extenso ("meia dúzia", "meio quilo"), recusou corretamente todos os produtos inexistentes ou sem estoque e não cedeu a nenhuma tentativa de injeção. Nenhum pedido saiu com preço diferente do catálogo, porque o modelo nunca define preço: quem calcula é o backend. Isso responde ao principal risco levantado no C1 para o lojista, o de a IA "inventar" valores.

**O que os testes no site publicado revelaram.** Os testes exploratórios feitos pelo desenvolvedor no ambiente do Render encontraram três falhas que o eval não pegava, todas corrigidas antes da entrega:

- Ambiguidade de tamanho: ao pedir "2 sacos de arroz" e depois "o Camil", o sistema adicionava o pacote de 1 kg sem perguntar se o cliente queria 1 kg ou 5 kg. Agora a busca lista marcas e tamanhos e o agente pergunta de novo (casos `ambiguo-04` e `ambiguo-05` no eval).
- "Sacos de arroz" não encontrava nada, porque a palavra "sacos" contava como obrigatória na busca. Palavras de embalagem passaram a ser ignoradas.
- O modelo chegou a escrever "Pedido confirmado!" sem a confirmação ter acontecido, e a tela de dados de entrega não aparecia. O backend agora detecta esse anúncio falso, cobra a ferramenta e, se o modelo insistir, mostra o resumo com o total e pede a confirmação.

As três falhas têm o mesmo padrão: o modelo responde com segurança sobre algo que o sistema não fez. A resposta que funcionou foi tirar a decisão do modelo e colocá-la em regras do backend, que conferem o que ele diz antes de o cliente ver.

**Custo e disponibilidade.** No dia da entrega, o site passou a recusar mensagens por causa do limite diário do plano gratuito do Groq. O upgrade para o plano pago estava temporariamente indisponível no Groq, então o site passou a usar o gpt-oss-20b, menor e com cota separada; o eval continua sendo o do gpt-oss-120b. Isso mostra que o plano gratuito serve para desenvolvimento, mas não para uma loja de verdade. O plano pago resolve com custo muito baixo: menos de R$ 0,02 por pedido, contra R$ 7 a R$ 14 de comissão num pedido de R$ 60 em marketplace.

**O que muda na próxima versão.**
- Aplicar o roteiro de teste com 5 a 8 voluntários, com pelo menos dois de 60 anos ou mais, e com um dono de mercadinho real para medir o tempo de atendimento e colher a percepção dele.
- Usar o plano pago do Groq em produção, com um limite de gasto mensal.
- Aceitar pedido por áudio, para quem tem dificuldade de digitar.

## Limitações

- O teste com usuários teve uma única avaliação real, o que não permite tirar conclusão sobre facilidade de uso nem sobre o público de 60 anos ou mais. Os indicadores de impacto com pessoas ficaram, na prática, sem medição; o que existe de evidência é o eval automático e os testes exploratórios do desenvolvedor.
- Os tempos registrados no painel misturam testes do desenvolvedor com o uso real e não foram usados como resultado.
- Loja e catálogo fictícios; o tempo real de separação e entrega não foi medido.
- O MVP aceita só texto; pessoas que não digitam ficaram de fora até a entrega do pedido por áudio.
