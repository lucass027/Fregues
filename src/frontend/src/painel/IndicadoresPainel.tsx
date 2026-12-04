import { useEffect, useState } from 'react'
import { api, ErroApi, type Indicadores } from '../api'
import { formatarMoeda } from '../formatar'

interface Props {
  token: string
  aoExpirar: () => void
}

const faixas: Record<string, string> = {
  'ate-29': 'Até 29 anos',
  '30-44': '30 a 44 anos',
  '45-59': '45 a 59 anos',
  '60-mais': '60 anos ou mais',
  'prefiro-nao-dizer': 'Prefiro não dizer',
  'nao-informada': 'Não informada'
}

function numero(valor: number | null, sufixo = ''): string {
  return valor === null ? '—' : `${valor.toLocaleString('pt-BR', { maximumFractionDigits: 1 })}${sufixo}`
}

function moeda(valor: number | null): string {
  return valor === null ? '—' : formatarMoeda(valor)
}

export default function IndicadoresPainel({ token, aoExpirar }: Props) {
  const [dados, setDados] = useState<Indicadores | null>(null)

  useEffect(() => {
    api
      .indicadores(token)
      .then(setDados)
      .catch((e) => {
        if (e instanceof ErroApi && e.status === 401) {
          aoExpirar()
        }
      })
  }, [token, aoExpirar])

  if (!dados) {
    return <p>Carregando indicadores...</p>
  }

  const cartoes = [
    { titulo: 'Conversas iniciadas', valor: numero(dados.sessoes) },
    { titulo: 'Pedidos concluídos', valor: numero(dados.pedidos) },
    { titulo: 'Conversas que viraram pedido', valor: numero(dados.taxaConclusao, '%') },
    { titulo: 'Tempo até o pedido (mediana)', valor: numero(dados.minutosMedianaAtePedido, ' min') },
    { titulo: 'Tempo até a loja aceitar', valor: numero(dados.minutosMediosAteAceite, ' min') },
    { titulo: 'Tempo de resposta da IA (p95)', valor: dados.latenciaP95Ms === null ? '—' : `${(dados.latenciaP95Ms / 1000).toLocaleString('pt-BR', { maximumFractionDigits: 1 })} s` },
    { titulo: 'Chamadas ao LLM por pedido', valor: numero(dados.chamadasLlmPorPedido) },
    { titulo: 'Custo de API por pedido (estimado)', valor: dados.custoApiPorPedidoReais === null ? '—' : `R$ ${dados.custoApiPorPedidoReais.toLocaleString('pt-BR', { maximumFractionDigits: 4 })}` },
    { titulo: 'Ticket médio', valor: moeda(dados.ticketMedio) },
    { titulo: 'Comissão evitada (12%)', valor: moeda(dados.comissaoEvitada12) },
    { titulo: 'Comissão evitada (23%)', valor: moeda(dados.comissaoEvitada23) },
    { titulo: 'Facilidade de uso (SUS, meta 68)', valor: numero(dados.susMedio) },
    { titulo: 'SUS de quem tem 60 anos ou mais', valor: numero(dados.susMedio60Mais) },
    { titulo: 'Fizeram o pedido sem ajuda', valor: numero(dados.percentualSemAjuda, '%') },
    { titulo: 'Avaliações respondidas', valor: numero(dados.avaliacoes) },
    { titulo: 'Preços inventados corrigidos', valor: `${dados.alucinacoesCorrigidas} corrigidos · ${dados.alucinacoesNaoCorrigidas} não corrigidos` }
  ]

  return (
    <section aria-label="Indicadores">
      <h2>Indicadores de impacto</h2>
      <p className="nota">Modelo: {dados.modelo || '—'}. Os valores consideram todas as conversas registradas no banco.</p>
      <div className="cartoes">
        {cartoes.map((cartao) => (
          <div key={cartao.titulo} className="cartao-indicador">
            <span>{cartao.titulo}</span>
            <strong>{cartao.valor}</strong>
          </div>
        ))}
      </div>
      <h3>Tempo até o pedido por faixa de idade</h3>
      <table>
        <thead>
          <tr>
            <th>Faixa</th>
            <th>Pedidos</th>
            <th>Tempo médio</th>
          </tr>
        </thead>
        <tbody>
          {dados.porFaixaEtaria.map((faixa) => (
            <tr key={faixa.faixaEtaria}>
              <td>{faixas[faixa.faixaEtaria] ?? faixa.faixaEtaria}</td>
              <td>{faixa.pedidos}</td>
              <td>{numero(faixa.minutosMedios, ' min')}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}
