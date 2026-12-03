# Deploy no Render com banco no Neon

O Freguês roda como um único serviço Docker no Render (API + frontend) e usa um PostgreSQL gratuito no Neon. Leva uns 20 minutos na primeira vez.

## 1. Chave do Groq

1. Entre em [console.groq.com](https://console.groq.com) com Google ou GitHub.
2. **API Keys → Create API Key**. Copie a chave (`gsk_...`) e guarde num lugar seguro. Nunca faça commit dela.

## 2. Banco no Neon

1. Crie uma conta em [neon.tech](https://neon.tech) e um projeto, na região mais próxima disponível.
2. No painel do projeto, clique em **Connect** e copie a *connection string* no formato `postgresql://usuario:senha@host/banco?sslmode=require`.

A API aceita esse formato direto e cria as tabelas e o catálogo na primeira vez que sobe.

## 3. Serviço no Render

1. Crie uma conta em [render.com](https://render.com) com o GitHub e autorize o repositório `Fregues`.
2. **New → Blueprint** e escolha o repositório. O Render lê o `render.yaml` e cria o serviço `fregues` (Docker, plano Free).
3. Preencha as variáveis pedidas:

| Variável | Valor |
| --- | --- |
| `GROQ_API_KEY` | A chave do passo 1 |
| `ConnectionStrings__Fregues` | A connection string do Neon |
| `Painel__Senha` | Uma senha para o painel do lojista |

4. Aguarde o build (5 a 10 minutos na primeira vez). Quando terminar, abra `https://<seu-servico>.onrender.com/api/saude`: deve responder `{"status":"ok","modoSimulado":false}`.
5. Coloque a URL pública no README.

## Observações

- O serviço gratuito hiberna após 15 minutos sem acesso, e a primeira visita seguinte demora cerca de um minuto. Antes de gravar o vídeo ou testar com usuários, abra a URL uma vez.
- Cada push na `main` faz um novo deploy (`autoDeploy: true`).
- Para demonstrar sem gastar cota do Groq, defina `Llm__Modo=simulado`; a tela mostra o aviso de modo de demonstração.
- Os logs ficam na aba **Logs** do serviço. Erros do Groq aparecem como `Groq respondeu 429` (limite) ou `401` (chave inválida).
