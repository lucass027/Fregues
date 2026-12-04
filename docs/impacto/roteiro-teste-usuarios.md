# Roteiro do teste com usuários

Teste de usabilidade do MVP com voluntários, para medir os indicadores de impacto definidos no C1. Cada sessão leva uns 15 minutos por pessoa.

O teste pode ser presencial (com a ficha de observação abaixo) ou a distância: o voluntário recebe o link e a tarefa por mensagem, faz o pedido no próprio celular e responde a avaliação que o site mostra logo depois do pedido. No teste a distância não há ficha; os dados vêm da avaliação e da aba **Indicadores** do painel.

## Quem participa

- 5 a 8 voluntários, se possível com pelo menos 2 pessoas de 60 anos ou mais.
- 1 dono ou funcionário de mercadinho, se possível, para a parte do lojista.
- Use o celular do próprio voluntário, quando ele quiser, para ficar mais perto do uso real.

## Antes de começar

1. Abra a URL pública uma vez (o Render gratuito demora cerca de um minuto para acordar).
2. Leia o termo abaixo e peça o "sim" do voluntário. Não grave rosto nem voz sem autorização.

> Este é um teste de um projeto da faculdade (FAESA). Você vai fazer um pedido de mentira num mercadinho fictício, conversando com um assistente de inteligência artificial. Nada será cobrado nem entregue. Vamos anotar o tempo e se você precisou de ajuda, sem o seu nome. Você pode parar quando quiser. Tudo bem participar?

3. No formulário de entrega, oriente a usar dados fictícios (nome inventado, telefone 27 99999-0000, endereço inventado) e a escolher a faixa de idade, se quiser.

## Tarefa

Leia em voz alta:

> "Você precisa comprar 2 pacotes de arroz de 5 quilos, 1 óleo de soja e 1 refrigerante de 2 litros, para entregar no bairro Jardim da Penha, pagando com Pix. Faça o pedido pelo site."

Não explique como usar. Se a pessoa travar por mais de 1 minuto, ajude e anote.

## Ficha de observação (uma por voluntário)

| Campo | Anotação |
| --- | --- |
| Código do voluntário | V1, V2... (sem nome) |
| Faixa de idade | até 29 / 30–44 / 45–59 / 60 ou mais |
| Usa compras pela internet? | sim / às vezes / não |
| Concluiu o pedido? | sim / não |
| Precisou de ajuda? | não / sim — em quê |
| Tempo até o pedido | ver painel → Pedidos (horário) ou cronômetro |
| Itens e quantidades certos? | sim / não — o que saiu errado |
| Comentários espontâneos | |

## Questionário SUS (System Usability Scale)

O questionário aparece no próprio site, logo depois que o pedido é enviado, e é opcional. A pessoa marca de 1 (discordo totalmente) a 5 (concordo totalmente) para cada frase e diz se precisou de ajuda de alguém. "Sistema" foi trocado por "site", como o SUS permite, e a frase 5 foi escrita de forma mais simples:

1. Eu usaria este site com frequência.
2. Achei o site mais complicado do que precisava ser.
3. Achei o site fácil de usar.
4. Eu precisaria da ajuda de alguém para conseguir usar este site.
5. As partes do site funcionam bem juntas.
6. Achei o site cheio de coisas sem sentido ou contraditórias.
7. Acho que a maioria das pessoas aprenderia a usar este site rapidamente.
8. Achei o site difícil e cansativo de usar.
9. Me senti seguro usando o site.
10. Precisei aprender muitas coisas antes de conseguir usar este site.

**Cálculo (feito pelo backend):** nas perguntas ímpares, nota − 1; nas pares, 5 − nota. Soma × 2,5, de 0 a 100. A meta do C1 é 68 ou mais. A média geral e a de quem tem 60 anos ou mais aparecem na aba **Indicadores** do painel.

## Parte do lojista (opcional)

1. Peça para ele simular o atendimento manual de um pedido de 4 itens por WhatsApp (ler, conferir preço, somar, responder) e cronometre.
2. Mostre o painel, peça para aceitar um pedido recebido (mudar o status para "Em separação") e cronometre.
3. Pergunte: o que ajudaria? O que atrapalha? Usaria no dia a dia? Quanto pagaria?

## Depois do teste

- Os tempos, a taxa de conclusão por faixa de idade, a nota SUS, o percentual sem ajuda e o consumo de tokens ficam na aba **Indicadores** do painel.
- Passe as fichas e as notas SUS para a [análise de impacto](analise-de-impacto.md).
