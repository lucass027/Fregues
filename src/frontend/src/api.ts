const base = (import.meta.env.VITE_API_URL as string | undefined) ?? ''

export interface ItemCarrinho {
  produtoId: number
  nome: string
  quantidade: number
  unidade: string
  precoUnitario: number
  total: number
}

export interface Carrinho {
  itens: ItemCarrinho[]
  subtotal: number
  bairro: string | null
  taxaEntrega: number | null
  total: number | null
  pedidoMinimo: number
}

export type EstadoSessao = 'MontandoPedido' | 'AguardandoDadosEntrega' | 'Finalizada'

export interface RespostaChat {
  sessaoId: string
  resposta: string
  carrinho: Carrinho
  estado: EstadoSessao
  modoSimulado: boolean
}

export interface Loja {
  nome: string
  bairro: string
  cidade: string
  whatsapp: string
  pedidoMinimo: number
  bairros: { bairro: string; taxa: number }[]
  modoSimulado: boolean
}

export type FormaPagamento = 'Dinheiro' | 'Cartao' | 'Pix'

export interface DadosPedido {
  sessaoId: string
  nome: string
  telefone: string
  endereco: string
  bairro: string
  formaPagamento: FormaPagamento
  trocoPara?: number | null
  observacao?: string
  faixaEtaria?: string | null
}

export interface PedidoCriado {
  pedidoId: number
  subtotal: number
  taxaEntrega: number
  total: number
  status: string
}

export interface PedidoPainel {
  id: number
  criadoEm: string
  status: string
  nomeCliente: string
  telefone: string
  endereco: string
  bairro: string
  formaPagamento: string
  trocoPara: number | null
  observacao: string | null
  subtotal: number
  taxaEntrega: number
  total: number
  itens: { nome: string; quantidade: number; unidade: string; precoUnitario: number; total: number }[]
}

export interface ProdutoPainel {
  id: number
  nome: string
  categoria: string
  unidade: string
  preco: number
  estoque: number
  ativo: boolean
}

export interface Indicadores {
  sessoes: number
  pedidos: number
  taxaConclusao: number | null
  minutosMediosAtePedido: number | null
  minutosMedianaAtePedido: number | null
  porFaixaEtaria: { faixaEtaria: string; pedidos: number; minutosMedios: number | null }[]
  minutosMediosAteAceite: number | null
  latenciaMediaMs: number | null
  latenciaP95Ms: number | null
  chamadasLlmPorPedido: number | null
  tokensPorPedido: number | null
  custoApiPorPedidoReais: number | null
  ticketMedio: number | null
  comissaoEvitada12: number | null
  comissaoEvitada23: number | null
  alucinacoesCorrigidas: number
  alucinacoesNaoCorrigidas: number
  modelo: string
  avaliacoes: number
  susMedio: number | null
  susMedio60Mais: number | null
  percentualSemAjuda: number | null
}

export interface DadosAvaliacao {
  sessaoId: string
  respostas: number[]
  precisouDeAjuda: boolean
  comentario: string | null
}

export class ErroApi extends Error {
  constructor(
    message: string,
    public readonly status: number,
    public readonly detalhes: string[] = []
  ) {
    super(message)
  }
}

async function requisitar<T>(caminho: string, opcoes: RequestInit = {}, token?: string): Promise<T> {
  const cabecalhos: Record<string, string> = { 'Content-Type': 'application/json' }
  if (token) {
    cabecalhos.Authorization = `Bearer ${token}`
  }

  let resposta: Response
  try {
    resposta = await fetch(`${base}${caminho}`, { ...opcoes, headers: { ...cabecalhos, ...(opcoes.headers ?? {}) } })
  } catch {
    throw new ErroApi('Sem conexão com a loja. Verifique a internet e tente de novo.', 0)
  }

  if (!resposta.ok) {
    let mensagem = 'Algo deu errado. Tente de novo.'
    let detalhes: string[] = []
    try {
      const corpo = await resposta.json()
      mensagem = corpo.erro ?? mensagem
      detalhes = corpo.detalhes ?? []
    } catch {
      if (resposta.status === 429) {
        mensagem = 'Muitas mensagens em pouco tempo. Aguarde um minuto.'
      }
    }
    throw new ErroApi(mensagem, resposta.status, detalhes)
  }

  return (await resposta.json()) as T
}

export const api = {
  loja: () => requisitar<Loja>('/api/loja'),
  enviarMensagem: (sessaoId: string | null, mensagem: string) =>
    requisitar<RespostaChat>('/api/chat', { method: 'POST', body: JSON.stringify({ sessaoId, mensagem }) }),
  criarPedido: (dados: DadosPedido) =>
    requisitar<PedidoCriado>('/api/pedidos', { method: 'POST', body: JSON.stringify(dados) }),
  avaliar: (pedidoId: number, dados: DadosAvaliacao) =>
    requisitar<{ pontuacao: number }>(`/api/pedidos/${pedidoId}/avaliacao`, { method: 'POST', body: JSON.stringify(dados) }),
  entrarNoPainel: (senha: string) =>
    requisitar<{ token: string }>('/api/painel/login', { method: 'POST', body: JSON.stringify({ senha }) }),
  pedidos: (token: string) => requisitar<PedidoPainel[]>('/api/painel/pedidos', {}, token),
  alterarStatus: (token: string, id: number, status: string) =>
    requisitar<PedidoPainel>(`/api/painel/pedidos/${id}/status`, { method: 'PATCH', body: JSON.stringify({ status }) }, token),
  produtos: (token: string, busca: string) =>
    requisitar<ProdutoPainel[]>(`/api/painel/produtos${busca ? `?busca=${encodeURIComponent(busca)}` : ''}`, {}, token),
  alterarProduto: (token: string, id: number, dados: { estoque?: number; preco?: number; ativo?: boolean }) =>
    requisitar<ProdutoPainel>(`/api/painel/produtos/${id}`, { method: 'PATCH', body: JSON.stringify(dados) }, token),
  indicadores: (token: string) => requisitar<Indicadores>('/api/painel/indicadores', {}, token)
}
