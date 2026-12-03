import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import Chat from './Chat'

const loja = {
  nome: 'Mercadinho Bom Preço',
  bairro: 'Jardim da Penha',
  cidade: 'Vitória - ES',
  whatsapp: '(27) 99999-0000',
  pedidoMinimo: 20,
  bairros: [{ bairro: 'Jardim da Penha', taxa: 3 }],
  modoSimulado: false
}

const carrinho = {
  itens: [{ produtoId: 2, nome: 'Arroz Branco Tipo 1 Tio João 5 kg', quantidade: 2, unidade: 'pacote', precoUnitario: 31.9, total: 63.8 }],
  subtotal: 63.8,
  bairro: 'Jardim da Penha',
  taxaEntrega: 3,
  total: 66.8,
  pedidoMinimo: 20
}

function json(corpo: unknown, status = 200) {
  return Promise.resolve(new Response(JSON.stringify(corpo), { status, headers: { 'Content-Type': 'application/json' } }))
}

describe('Chat', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
  })

  it('envia a mensagem e mostra a resposta e o carrinho', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation((entrada) => {
      const url = String(entrada)
      if (url.endsWith('/api/loja')) return json(loja)
      return json({ sessaoId: 'abc', resposta: 'Coloquei 2 pacotes de arroz.', carrinho, estado: 'MontandoPedido', modoSimulado: false })
    })

    render(<Chat />)
    await userEvent.type(screen.getByLabelText('Sua mensagem'), 'quero 2 arroz de 5 kg')
    await userEvent.click(screen.getByRole('button', { name: 'Enviar' }))

    expect(await screen.findByText('Coloquei 2 pacotes de arroz.')).toBeInTheDocument()
    expect(screen.getByText('quero 2 arroz de 5 kg')).toBeInTheDocument()
    expect(screen.getByText(/66,80/)).toBeInTheDocument()
    const chamada = fetchMock.mock.calls.find(([url]) => String(url).endsWith('/api/chat'))!
    expect(JSON.parse(String(chamada[1]!.body))).toEqual({ sessaoId: null, mensagem: 'quero 2 arroz de 5 kg' })
  })

  it('mostra negrito da resposta sem os asteriscos', async () => {
    vi.spyOn(globalThis, 'fetch').mockImplementation((entrada) => {
      if (String(entrada).endsWith('/api/loja')) return json(loja)
      return json({ sessaoId: 'abc', resposta: 'Temos o **Arroz Camil 5 kg**.', carrinho, estado: 'MontandoPedido', modoSimulado: false })
    })

    render(<Chat />)
    await userEvent.type(screen.getByLabelText('Sua mensagem'), 'arroz')
    await userEvent.click(screen.getByRole('button', { name: 'Enviar' }))

    const destaque = await screen.findByText('Arroz Camil 5 kg')
    expect(destaque.tagName).toBe('STRONG')
    expect(screen.queryByText(/\*\*/)).not.toBeInTheDocument()
  })

  it('mostra aviso amigável quando a IA está indisponível', async () => {
    vi.spyOn(globalThis, 'fetch').mockImplementation((entrada) => {
      if (String(entrada).endsWith('/api/loja')) return json(loja)
      return json({ erro: 'O assistente está com muita procura agora. Tente de novo em alguns segundos.' }, 503)
    })

    render(<Chat />)
    await userEvent.type(screen.getByLabelText('Sua mensagem'), 'oi')
    await userEvent.click(screen.getByRole('button', { name: 'Enviar' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('muita procura')
  })

  it('pede os dados de entrega depois da confirmação e envia o pedido', async () => {
    vi.spyOn(globalThis, 'fetch').mockImplementation((entrada) => {
      const url = String(entrada)
      if (url.endsWith('/api/loja')) return json(loja)
      if (url.endsWith('/api/pedidos')) return json({ pedidoId: 42, subtotal: 63.8, taxaEntrega: 3, total: 66.8, status: 'Recebido' }, 201)
      return json({ sessaoId: 'abc', resposta: 'Pedido confirmado!', carrinho, estado: 'AguardandoDadosEntrega', modoSimulado: false })
    })

    render(<Chat />)
    await userEvent.type(screen.getByLabelText('Sua mensagem'), 'confirmo')
    await userEvent.click(screen.getByRole('button', { name: 'Enviar' }))

    expect(await screen.findByRole('form', { name: 'Dados de entrega' })).toBeInTheDocument()
    expect(screen.getByText(/não são enviados para a inteligência artificial/)).toBeInTheDocument()

    await userEvent.type(screen.getByLabelText('Nome de quem vai receber'), 'Dona Maria')
    await userEvent.type(screen.getByLabelText('Telefone com DDD'), '27999991234')
    await userEvent.type(screen.getByLabelText(/Endereço/), 'Rua A, 10')
    await waitFor(() => expect(screen.getByLabelText('Bairro')).toHaveValue('Jardim da Penha'))
    await userEvent.click(screen.getByRole('button', { name: 'Enviar pedido para a loja' }))

    expect(await screen.findByText('Pedido nº 42 enviado!')).toBeInTheDocument()
  })

  it('mostra os erros de validação do pedido', async () => {
    vi.spyOn(globalThis, 'fetch').mockImplementation((entrada) => {
      const url = String(entrada)
      if (url.endsWith('/api/loja')) return json(loja)
      if (url.endsWith('/api/pedidos')) return json({ erro: 'Não foi possível registrar o pedido.', detalhes: ['Informe um telefone com DDD.'] }, 400)
      return json({ sessaoId: 'abc', resposta: 'Pedido confirmado!', carrinho, estado: 'AguardandoDadosEntrega', modoSimulado: false })
    })

    render(<Chat />)
    await userEvent.type(screen.getByLabelText('Sua mensagem'), 'confirmo')
    await userEvent.click(screen.getByRole('button', { name: 'Enviar' }))
    await screen.findByRole('form', { name: 'Dados de entrega' })
    await userEvent.type(screen.getByLabelText('Nome de quem vai receber'), 'Ana')
    await userEvent.type(screen.getByLabelText('Telefone com DDD'), '123')
    await userEvent.type(screen.getByLabelText(/Endereço/), 'Rua B, 20')
    await userEvent.click(screen.getByRole('button', { name: 'Enviar pedido para a loja' }))

    expect(await screen.findByText('Informe um telefone com DDD.')).toBeInTheDocument()
  })
})
