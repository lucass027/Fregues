import { useEffect, useRef, useState, type FormEvent } from 'react'
import { api, ErroApi, type Carrinho as CarrinhoDados, type EstadoSessao, type Loja, type PedidoCriado } from '../api'
import { formatarMoeda } from '../formatar'
import Carrinho from './Carrinho'
import FormularioEntrega from './FormularioEntrega'
import QuestionarioUso from './QuestionarioUso'

interface Mensagem {
  autor: 'cliente' | 'loja'
  texto: string
}

const sugestoes = ['Ver meu carrinho', 'Qual o horário da loja?', 'Quais formas de pagamento?']

function comNegrito(texto: string) {
  return texto.split(/\*\*(.+?)\*\*/g).map((parte, indice) => (indice % 2 === 1 ? <strong key={indice}>{parte}</strong> : parte))
}

export default function Chat() {
  const [loja, setLoja] = useState<Loja | null>(null)
  const [mensagens, setMensagens] = useState<Mensagem[]>([])
  const [texto, setTexto] = useState('')
  const [sessaoId, setSessaoId] = useState<string | null>(null)
  const [carrinho, setCarrinho] = useState<CarrinhoDados | null>(null)
  const [estado, setEstado] = useState<EstadoSessao>('MontandoPedido')
  const [carregando, setCarregando] = useState(false)
  const [erro, setErro] = useState<string | null>(null)
  const [pedido, setPedido] = useState<PedidoCriado | null>(null)
  const [modoSimulado, setModoSimulado] = useState(false)
  const listaMensagens = useRef<HTMLDivElement>(null)

  useEffect(() => {
    api
      .loja()
      .then((dados) => {
        setLoja(dados)
        setModoSimulado(dados.modoSimulado)
      })
      .catch(() => setLoja(null))
  }, [])

  useEffect(() => {
    const lista = listaMensagens.current
    lista?.scrollTo?.({ top: lista.scrollHeight, behavior: 'smooth' })
  }, [mensagens, carregando, estado])

  async function enviar(mensagem: string) {
    const conteudo = mensagem.trim()
    if (!conteudo || carregando) {
      return
    }

    setErro(null)
    setTexto('')
    setMensagens((atuais) => [...atuais, { autor: 'cliente', texto: conteudo }])
    setCarregando(true)

    try {
      const resposta = await api.enviarMensagem(sessaoId, conteudo)
      setSessaoId(resposta.sessaoId)
      setCarrinho(resposta.carrinho)
      setEstado(resposta.estado)
      setModoSimulado(resposta.modoSimulado)
      setMensagens((atuais) => [...atuais, { autor: 'loja', texto: resposta.resposta }])
    } catch (e) {
      setErro(e instanceof ErroApi ? e.message : 'Algo deu errado. Tente de novo.')
    } finally {
      setCarregando(false)
    }
  }

  function aoEnviar(evento: FormEvent) {
    evento.preventDefault()
    void enviar(texto)
  }

  const whatsapp = loja ? `https://wa.me/55${loja.whatsapp.replace(/\D/g, '')}` : null

  return (
    <div className="pagina pagina-loja">
      <header className="topo">
        <div>
          <h1>{loja?.nome ?? 'Mercado'}</h1>
          <p className="subtitulo">Peça pela conversa e receba em casa</p>
          {loja && (
            <p className="endereco">
              {loja.bairro}, {loja.cidade}
            </p>
          )}
        </div>
        {whatsapp && (
          <a className="link-whatsapp" href={whatsapp} target="_blank" rel="noreferrer">
            Falar com a loja
          </a>
        )}
      </header>

      <main className="conteudo">
        <section className="conversa" aria-label="Conversa">
          <p className="aviso-ia">
            Você está conversando com um assistente de inteligência artificial da loja. Preços e estoque vêm do sistema da loja.
          </p>
          {modoSimulado && <p className="aviso-simulado">Modo de demonstração: as respostas são simuladas, sem IA.</p>}
          <div className="mensagens" aria-live="polite" ref={listaMensagens}>
            <div className="balao loja">
              Olá! Diga o que você precisa, do jeito que preferir. Por exemplo: "quero 2 arroz de 5 kg e um óleo".
            </div>
            {mensagens.map((mensagem, indice) => (
              <div key={indice} className={`balao ${mensagem.autor}`}>
                {mensagem.autor === 'loja' ? comNegrito(mensagem.texto) : mensagem.texto}
              </div>
            ))}
            {carregando && <div className="balao loja digitando">Consultando a loja...</div>}
          </div>

          {erro && (
            <p className="erro" role="alert">
              {erro}
            </p>
          )}

          {pedido ? (
            <div className="pedido-enviado" role="status">
              <h2>Pedido nº {pedido.pedidoId} enviado!</h2>
              <p>Total: {formatarMoeda(pedido.total)}, pago na entrega.</p>
              <p>A loja vai separar seus produtos. A entrega leva em média de 40 a 60 minutos.</p>
              {sessaoId && <QuestionarioUso pedidoId={pedido.pedidoId} sessaoId={sessaoId} />}
              <button type="button" className="botao-secundario" onClick={() => window.location.reload()}>
                Fazer outro pedido
              </button>
            </div>
          ) : estado === 'AguardandoDadosEntrega' && sessaoId ? (
            <FormularioEntrega sessaoId={sessaoId} loja={loja} bairroSugerido={carrinho?.bairro ?? null} aoConcluir={setPedido} />
          ) : (
            <>
              <div className="sugestoes">
                {sugestoes.map((sugestao) => (
                  <button key={sugestao} type="button" onClick={() => void enviar(sugestao)} disabled={carregando}>
                    {sugestao}
                  </button>
                ))}
              </div>
              <form className="entrada" onSubmit={aoEnviar}>
                <label htmlFor="mensagem" className="somente-leitor">
                  Sua mensagem
                </label>
                <input
                  id="mensagem"
                  value={texto}
                  onChange={(e) => setTexto(e.target.value)}
                  placeholder="Escreva aqui o que você quer"
                  maxLength={500}
                  autoComplete="off"
                />
                <button type="submit" className="botao-principal" disabled={carregando || !texto.trim()}>
                  Enviar
                </button>
              </form>
            </>
          )}
        </section>

        <Carrinho carrinho={carrinho} />
      </main>

      <footer className="rodape">
        Foto:{' '}
        <a href="https://unsplash.com/photos/pile-of-grocery-items-ezeC8-clZSs" target="_blank" rel="noreferrer">
          Fikri Rasyid, Unsplash
        </a>
      </footer>
    </div>
  )
}
