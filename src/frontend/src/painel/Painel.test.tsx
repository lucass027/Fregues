import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import Painel from './Painel'

function json(corpo: unknown, status = 200) {
  return Promise.resolve(new Response(JSON.stringify(corpo), { status, headers: { 'Content-Type': 'application/json' } }))
}

const pedido = {
  id: 7,
  criadoEm: '2026-12-03T14:00:00Z',
  status: 'Recebido',
  nomeCliente: 'Seu José',
  telefone: '27988887777',
  endereco: 'Rua da Lama, 5',
  bairro: 'Mata da Praia',
  formaPagamento: 'Dinheiro',
  trocoPara: 50,
  observacao: null,
  subtotal: 26.97,
  taxaEntrega: 5,
  total: 31.97,
  itens: [{ nome: 'Feijão Carioca Camil 1 kg', quantidade: 3, unidade: 'pacote', precoUnitario: 8.99, total: 26.97 }]
}

describe('Painel', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    window.sessionStorage.clear()
  })

  it('mostra erro com senha incorreta', async () => {
    vi.spyOn(globalThis, 'fetch').mockImplementation(() => json({ erro: 'Senha incorreta.' }, 401))

    render(<Painel />)
    await userEvent.type(screen.getByLabelText('Senha'), 'errada')
    await userEvent.click(screen.getByRole('button', { name: 'Entrar' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Senha incorreta.')
  })

  it('lista os pedidos depois do login', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation((entrada) => {
      const url = String(entrada)
      if (url.endsWith('/api/painel/login')) return json({ token: 'token-123' })
      return json([pedido])
    })

    render(<Painel />)
    await userEvent.type(screen.getByLabelText('Senha'), 'certa')
    await userEvent.click(screen.getByRole('button', { name: 'Entrar' }))

    expect(await screen.findByText('Pedido nº 7')).toBeInTheDocument()
    expect(screen.getByText(/troco para R\$\s50,00/)).toBeInTheDocument()
    const chamadaPedidos = fetchMock.mock.calls.find(([url]) => String(url).endsWith('/api/painel/pedidos'))!
    expect((chamadaPedidos[1]!.headers as Record<string, string>).Authorization).toBe('Bearer token-123')
  })

  it('volta para o login quando o token expira', async () => {
    window.sessionStorage.setItem('fregues-painel', 'expirado')
    vi.spyOn(globalThis, 'fetch').mockImplementation(() => json({ erro: 'Acesso ao painel não autorizado.' }, 401))

    render(<Painel />)

    expect(await screen.findByText('Sua sessão expirou. Entre de novo.')).toBeInTheDocument()
  })
})
