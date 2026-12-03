import { useCallback, useEffect, useState } from 'react'
import { api, ErroApi, type PedidoPainel } from '../api'
import { formatarDataHora, formatarMoeda, formatarQuantidade } from '../formatar'

interface Props {
  token: string
  aoExpirar: () => void
}

const status = [
  { valor: 'Recebido', rotulo: 'Recebido' },
  { valor: 'EmSeparacao', rotulo: 'Em separação' },
  { valor: 'SaiuParaEntrega', rotulo: 'Saiu para entrega' },
  { valor: 'Entregue', rotulo: 'Entregue' },
  { valor: 'Cancelado', rotulo: 'Cancelado' }
]

const pagamentos: Record<string, string> = { Pix: 'Pix', Cartao: 'Cartão', Dinheiro: 'Dinheiro' }

export default function Pedidos({ token, aoExpirar }: Props) {
  const [pedidos, setPedidos] = useState<PedidoPainel[]>([])
  const [erro, setErro] = useState<string | null>(null)

  const carregar = useCallback(async () => {
    try {
      setPedidos(await api.pedidos(token))
      setErro(null)
    } catch (e) {
      if (e instanceof ErroApi && e.status === 401) {
        aoExpirar()
        return
      }
      setErro('Não foi possível carregar os pedidos.')
    }
  }, [token, aoExpirar])

  useEffect(() => {
    void carregar()
    const intervalo = window.setInterval(() => void carregar(), 15000)
    return () => window.clearInterval(intervalo)
  }, [carregar])

  async function mudarStatus(id: number, novo: string) {
    try {
      const atualizado = await api.alterarStatus(token, id, novo)
      setPedidos((atuais) => atuais.map((p) => (p.id === id ? atualizado : p)))
    } catch {
      setErro('Não foi possível mudar o status.')
    }
  }

  return (
    <section aria-label="Pedidos">
      <div className="barra">
        <h2>Pedidos</h2>
        <button type="button" className="botao-secundario" onClick={() => void carregar()}>
          Atualizar
        </button>
      </div>
      {erro && (
        <p className="erro" role="alert">
          {erro}
        </p>
      )}
      {pedidos.length === 0 && <p>Nenhum pedido ainda.</p>}
      <div className="lista-pedidos">
        {pedidos.map((pedido) => (
          <article key={pedido.id} className={`cartao-pedido status-${pedido.status}`}>
            <header>
              <strong>Pedido nº {pedido.id}</strong>
              <span>{formatarDataHora(pedido.criadoEm)}</span>
            </header>
            <p>
              <strong>{pedido.nomeCliente}</strong> · {pedido.telefone}
            </p>
            <p>
              {pedido.endereco} — {pedido.bairro}
            </p>
            {pedido.observacao && <p className="observacao">Obs.: {pedido.observacao}</p>}
            <ul>
              {pedido.itens.map((item, indice) => (
                <li key={indice}>
                  {formatarQuantidade(item.quantidade, item.unidade)} {item.nome} — {formatarMoeda(item.total)}
                </li>
              ))}
            </ul>
            <p>
              Total <strong>{formatarMoeda(pedido.total)}</strong> (entrega {formatarMoeda(pedido.taxaEntrega)}) ·{' '}
              {pagamentos[pedido.formaPagamento] ?? pedido.formaPagamento}
              {pedido.trocoPara ? ` · troco para ${formatarMoeda(pedido.trocoPara)}` : ''}
            </p>
            <label>
              Status
              <select value={pedido.status} onChange={(e) => void mudarStatus(pedido.id, e.target.value)}>
                {status.map((s) => (
                  <option key={s.valor} value={s.valor}>
                    {s.rotulo}
                  </option>
                ))}
              </select>
            </label>
          </article>
        ))}
      </div>
    </section>
  )
}
