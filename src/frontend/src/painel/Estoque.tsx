import { useEffect, useState } from 'react'
import { api, ErroApi, type ProdutoPainel } from '../api'
import { formatarMoeda } from '../formatar'

interface Props {
  token: string
  aoExpirar: () => void
}

export default function Estoque({ token, aoExpirar }: Props) {
  const [busca, setBusca] = useState('')
  const [produtos, setProdutos] = useState<ProdutoPainel[]>([])
  const [edicoes, setEdicoes] = useState<Record<number, string>>({})
  const [mensagem, setMensagem] = useState<string | null>(null)

  useEffect(() => {
    const espera = window.setTimeout(() => {
      api
        .produtos(token, busca)
        .then(setProdutos)
        .catch((e) => {
          if (e instanceof ErroApi && e.status === 401) {
            aoExpirar()
          }
        })
    }, 300)
    return () => window.clearTimeout(espera)
  }, [token, busca, aoExpirar])

  async function salvar(produto: ProdutoPainel) {
    const valor = Number((edicoes[produto.id] ?? '').replace(',', '.'))
    if (Number.isNaN(valor) || valor < 0) {
      setMensagem('Informe um estoque válido.')
      return
    }

    try {
      const atualizado = await api.alterarProduto(token, produto.id, { estoque: valor })
      setProdutos((atuais) => atuais.map((p) => (p.id === produto.id ? atualizado : p)))
      setEdicoes((atuais) => {
        const copia = { ...atuais }
        delete copia[produto.id]
        return copia
      })
      setMensagem(`Estoque de ${produto.nome} atualizado.`)
    } catch {
      setMensagem('Não foi possível salvar.')
    }
  }

  return (
    <section aria-label="Estoque">
      <div className="barra">
        <h2>Estoque</h2>
        <input type="search" placeholder="Buscar produto" value={busca} onChange={(e) => setBusca(e.target.value)} aria-label="Buscar produto" />
      </div>
      {mensagem && <p role="status">{mensagem}</p>}
      <table className="tabela-estoque">
        <thead>
          <tr>
            <th>Produto</th>
            <th>Preço</th>
            <th>Estoque</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          {produtos.map((produto) => (
            <tr key={produto.id} className={produto.estoque === 0 ? 'sem-estoque' : undefined}>
              <td>
                {produto.nome}
                <small>{produto.categoria}</small>
              </td>
              <td>{formatarMoeda(produto.preco)}</td>
              <td>
                <input
                  aria-label={`Estoque de ${produto.nome}`}
                  inputMode="decimal"
                  value={edicoes[produto.id] ?? String(produto.estoque)}
                  onChange={(e) => setEdicoes((atuais) => ({ ...atuais, [produto.id]: e.target.value }))}
                />
                <small>{produto.unidade === 'kg' ? 'kg' : 'un.'}</small>
              </td>
              <td>
                <button type="button" className="botao-secundario" disabled={edicoes[produto.id] === undefined} onClick={() => void salvar(produto)}>
                  Salvar
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}
