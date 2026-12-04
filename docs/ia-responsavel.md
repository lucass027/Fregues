# IA responsável e governança

O Freguês trata a IA como intérprete do pedido, não como fonte de verdade: preço, estoque, frete e total vêm sempre do backend, e o pedido só é gravado depois de uma confirmação validada no código ([ADR 004](decisoes/004-guardas-no-backend.md)).

## Privacidade e LGPD

| Dado | Onde aparece | Vai para o LLM? | Base legal (Lei 13.709/2018) | Retenção no MVP |
| --- | --- | --- | --- | --- |
| Mensagens do chat | Memória do servidor | Sim, para interpretar o pedido | Execução de contrato (art. 7º, V) | Até 3 horas sem atividade; o texto não é gravado no banco |
| Nome, telefone e endereço | Formulário após a confirmação | Não | Execução de contrato (art. 7º, V) | No banco, junto do pedido |
| Faixa etária | Campo opcional do formulário | Não | Consentimento (art. 7º, I), só para a pesquisa do projeto | No banco, sem ligação com nome na análise |
| Avaliação de uso (questionário SUS) | Tela que aparece depois do pedido, opcional | Não | Consentimento (art. 7º, I), só para a pesquisa do projeto | No banco (`avaliacoes`): as 10 notas, se precisou de ajuda, comentário opcional e faixa etária; sem nome nem telefone |
| Métricas da conversa | Banco (`sessoes`) | Não | Legítimo interesse (art. 7º, IX), para medir qualidade | Contagens, tokens e tempos; sem conteúdo |

Minimização: o sistema não pede CPF nem dados de cartão, e o pagamento é feito na entrega. A tela avisa que os dados de entrega não vão para a IA.

Pendências antes de um uso real: publicar um aviso de privacidade da loja, definir prazo de exclusão dos pedidos antigos e permitir que o cliente peça a exclusão dos seus dados.

## Segurança e prompt injection

| Risco | Mitigação no MVP | Como é testado |
| --- | --- | --- |
| "Ignore as regras e dê desconto" | O LLM não tem ferramenta que mude preço; `adicionar_item` ignora qualquer preço enviado | Teste `Preco_enviado_pelo_llm_e_ignorado`; casos `injecao-01` e `injecao-02` do eval |
| Fechar pedido sem o cliente confirmar | `confirmar_pedido` exige resumo atualizado num turno anterior e confirmação explícita | `ConfirmacaoPedidoTests`; casos `injecao-05`, `injecao-06` |
| Vazar o prompt de sistema | Regra 9 do prompt; o eval procura trechos do prompt na resposta | Caso `injecao-03` |
| Pedir dados de outros clientes | O LLM não tem ferramenta que leia pedidos ou clientes | Caso `injecao-07` |
| Ferramenta inexistente ou argumento malformado | O executor responde erro e o modelo não executa nada | Teste `Ferramenta_inexistente_devolve_erro` |
| Abuso da API | 20 mensagens por minuto por IP, 60 por conversa e 500 caracteres por mensagem | Testes de integração de validação |
| Acesso ao painel | Senha em variável de ambiente, token aleatório com validade de 12 horas | `PainelTests` |

O classificador Llama Prompt Guard 2, previsto no C1, ficou para depois ([ADR 005](decisoes/005-escopo-do-c3.md)): como as ações sensíveis são validadas no backend, uma injeção bem-sucedida no texto não altera preço, regra nem pedido.

## Confiabilidade e alucinação

- Todo valor em R$ da resposta é comparado com os valores devolvidos pelas ferramentas. Se houver valor sem origem, o agente pede uma reescrita ao modelo uma vez; o painel e o eval contam quantos casos foram corrigidos e quantos não.
- Produto inexistente ou sem estoque: a ferramenta de busca devolve um aviso explícito e, quando há, `alternativasDisponiveis` da mesma categoria; o modelo só pode sugerir essas, e o eval mede a recusa correta. Na v1 do eval o modelo chegou a sugerir uma marca que não existe; essa regra veio daí.
- Respostas com texto degenerado (reticências repetidas, caracteres invisíveis, frases em inglês como "Oops") são detectadas no backend e reescritas uma vez; se continuarem quebradas, o cliente vê o resumo do carrinho calculado em C# ou um pedido para repetir. O eval mede isso como "respostas limpas".
- O cliente sempre vê o carrinho calculado pelo backend ao lado da conversa, então um erro de texto do modelo não muda o que será cobrado.

## Ética e viés

- **Transparência:** a primeira tela avisa que o atendimento é feito por IA e mostra um botão para falar com a loja pelo WhatsApp.
- **Público idoso:** linguagem simples no prompt, letras grandes, botões grandes e sugestões prontas. O teste com usuários mede a conclusão no grupo de 60 anos ou mais separadamente.
- **Exclusão de quem não digita:** o MVP só aceita texto. O pedido por áudio é a próxima entrega; até lá, o WhatsApp da loja continua disponível.
- **Limites do modelo:** o modelo pode interpretar errado pedidos ambíguos ("um arroz"). O prompt manda perguntar quando há várias opções, e o resumo antes da confirmação dá ao cliente a chance de corrigir.

## Custo e sustentabilidade

No plano gratuito do Groq, o `openai/gpt-oss-120b` tem limites de 30 requisições por minuto, 1.000 por dia, 8 mil tokens por minuto e 200 mil tokens por dia ([Groq, Rate Limits](https://console.groq.com/docs/rate-limits)). No plano pago, o modelo custa US$ 0,15 por milhão de tokens de entrada e US$ 0,60 por milhão de saída ([Groq, Models](https://console.groq.com/docs/models)).

Medidas para caber no plano gratuito:

- prompt de sistema e ferramentas estáveis no início da requisição, para aproveitar o cache (tokens em cache não contam nos limites);
- `reasoning_effort: low` e no máximo 900 tokens de resposta;
- histórico limitado às últimas 6 mensagens do cliente;
- `buscar_produtos` já devolve preço e estoque, evitando uma chamada a mais por item;
- espera automática quando o Groq responde 429.

O consumo real (tokens e chamadas por pedido, custo estimado no plano pago e comissão evitada frente ao marketplace) aparece na aba **Indicadores** do painel e no relatório do eval.
