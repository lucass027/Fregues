import { useState, type FormEvent } from 'react'
import { api, ErroApi, type FormaPagamento, type Loja, type PedidoCriado } from '../api'

interface Props {
  sessaoId: string
  loja: Loja | null
  bairroSugerido: string | null
  aoConcluir: (pedido: PedidoCriado) => void
}

const faixas = [
  { valor: 'ate-29', rotulo: 'Até 29 anos' },
  { valor: '30-44', rotulo: '30 a 44 anos' },
  { valor: '45-59', rotulo: '45 a 59 anos' },
  { valor: '60-mais', rotulo: '60 anos ou mais' },
  { valor: 'prefiro-nao-dizer', rotulo: 'Prefiro não dizer' }
]

export default function FormularioEntrega({ sessaoId, loja, bairroSugerido, aoConcluir }: Props) {
  const [nome, setNome] = useState('')
  const [telefone, setTelefone] = useState('')
  const [endereco, setEndereco] = useState('')
  const [bairro, setBairro] = useState(bairroSugerido ?? '')
  const [pagamento, setPagamento] = useState<FormaPagamento>('Pix')
  const [troco, setTroco] = useState('')
  const [observacao, setObservacao] = useState('')
  const [faixaEtaria, setFaixaEtaria] = useState('')
  const [erros, setErros] = useState<string[]>([])
  const [enviando, setEnviando] = useState(false)

  async function enviar(evento: FormEvent) {
    evento.preventDefault()
    setEnviando(true)
    setErros([])
    try {
      const pedido = await api.criarPedido({
        sessaoId,
        nome,
        telefone,
        endereco,
        bairro,
        formaPagamento: pagamento,
        trocoPara: pagamento === 'Dinheiro' && troco ? Number(troco.replace(',', '.')) : null,
        observacao: observacao || undefined,
        faixaEtaria: faixaEtaria || null
      })
      aoConcluir(pedido)
    } catch (erro) {
      if (erro instanceof ErroApi) {
        setErros(erro.detalhes.length > 0 ? erro.detalhes : [erro.message])
      } else {
        setErros(['Não foi possível enviar o pedido.'])
      }
    } finally {
      setEnviando(false)
    }
  }

  return (
    <form className="formulario" onSubmit={enviar} aria-label="Dados de entrega">
      <h2>Dados para a entrega</h2>
      <p className="privacidade">
        Estes dados vão só para a loja, para fazer a entrega. Eles não são enviados para a inteligência artificial.
      </p>

      <label>
        Nome de quem vai receber
        <input value={nome} onChange={(e) => setNome(e.target.value)} autoComplete="name" required maxLength={80} />
      </label>

      <label>
        Telefone com DDD
        <input value={telefone} onChange={(e) => setTelefone(e.target.value)} inputMode="tel" autoComplete="tel" required maxLength={20} />
      </label>

      <label>
        Endereço (rua, número e complemento)
        <input value={endereco} onChange={(e) => setEndereco(e.target.value)} autoComplete="street-address" required maxLength={200} />
      </label>

      <label>
        Bairro
        <select value={bairro} onChange={(e) => setBairro(e.target.value)} required>
          <option value="">Escolha o bairro</option>
          {(loja?.bairros ?? []).map((b) => (
            <option key={b.bairro} value={b.bairro}>
              {b.bairro}
            </option>
          ))}
        </select>
      </label>

      <fieldset>
        <legend>Pagamento na entrega</legend>
        {(['Pix', 'Cartao', 'Dinheiro'] as FormaPagamento[]).map((forma) => (
          <label key={forma} className="opcao">
            <input type="radio" name="pagamento" value={forma} checked={pagamento === forma} onChange={() => setPagamento(forma)} />
            {forma === 'Cartao' ? 'Cartão (maquininha)' : forma}
          </label>
        ))}
      </fieldset>

      {pagamento === 'Dinheiro' && (
        <label>
          Troco para quanto? (opcional)
          <input value={troco} onChange={(e) => setTroco(e.target.value)} inputMode="decimal" placeholder="Ex.: 100" />
        </label>
      )}

      <label>
        Observação (opcional)
        <input value={observacao} onChange={(e) => setObservacao(e.target.value)} maxLength={300} placeholder="Ex.: portão azul, interfone 102" />
      </label>

      <label>
        Faixa de idade (opcional, só para a pesquisa do projeto)
        <select value={faixaEtaria} onChange={(e) => setFaixaEtaria(e.target.value)}>
          <option value="">Não informar</option>
          {faixas.map((f) => (
            <option key={f.valor} value={f.valor}>
              {f.rotulo}
            </option>
          ))}
        </select>
      </label>

      {erros.length > 0 && (
        <ul className="erros" role="alert">
          {erros.map((erro) => (
            <li key={erro}>{erro}</li>
          ))}
        </ul>
      )}

      <button type="submit" className="botao-principal" disabled={enviando}>
        {enviando ? 'Enviando...' : 'Enviar pedido para a loja'}
      </button>
    </form>
  )
}
