import type { Carrinho as CarrinhoDados } from '../api'
import { formatarMoeda, formatarQuantidade } from '../formatar'

interface Props {
  carrinho: CarrinhoDados | null
}

export default function Carrinho({ carrinho }: Props) {
  if (!carrinho || carrinho.itens.length === 0) {
    return (
      <section className="carrinho" aria-label="Carrinho">
        <h2>Seu carrinho</h2>
        <p className="carrinho-vazio">Ainda vazio. Diga o que você precisa na conversa.</p>
      </section>
    )
  }

  const falta = carrinho.pedidoMinimo - carrinho.subtotal

  return (
    <section className="carrinho" aria-label="Carrinho">
      <h2>Seu carrinho</h2>
      <ul>
        {carrinho.itens.map((item) => (
          <li key={item.produtoId}>
            <span className="item-nome">
              {formatarQuantidade(item.quantidade, item.unidade)} {item.nome}
            </span>
            <span className="item-valor">{formatarMoeda(item.total)}</span>
          </li>
        ))}
      </ul>
      <dl>
        <div>
          <dt>Subtotal</dt>
          <dd>{formatarMoeda(carrinho.subtotal)}</dd>
        </div>
        {carrinho.taxaEntrega !== null && (
          <div>
            <dt>Entrega ({carrinho.bairro})</dt>
            <dd>{formatarMoeda(carrinho.taxaEntrega)}</dd>
          </div>
        )}
        {carrinho.total !== null && (
          <div className="carrinho-total">
            <dt>Total</dt>
            <dd>{formatarMoeda(carrinho.total)}</dd>
          </div>
        )}
      </dl>
      {falta > 0 && <p className="aviso">Faltam {formatarMoeda(falta)} para o pedido mínimo.</p>}
    </section>
  )
}
