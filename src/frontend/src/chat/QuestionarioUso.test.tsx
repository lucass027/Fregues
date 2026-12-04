import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import QuestionarioUso, { frasesSus } from './QuestionarioUso'

describe('QuestionarioUso', () => {
  afterEach(() => {
    vi.restoreAllMocks()
  })

  it('avisa quais frases faltam antes de enviar', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch')
    render(<QuestionarioUso pedidoId={7} sessaoId="s1" />)

    await userEvent.click(screen.getAllByLabelText('1, discordo totalmente')[0])
    await userEvent.click(screen.getByRole('button', { name: 'Enviar avaliação' }))

    expect(screen.getByRole('alert')).toHaveTextContent('Faltou responder as frases 2, 3, 4, 5, 6, 7, 8, 9 e 10.')
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('envia as dez notas e agradece', async () => {
    const fetchMock = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValue(new Response(JSON.stringify({ pontuacao: 100 }), { status: 201, headers: { 'Content-Type': 'application/json' } }))
    render(<QuestionarioUso pedidoId={7} sessaoId="s1" />)

    for (let i = 0; i < frasesSus.length; i++) {
      const nota = i % 2 === 0 ? '5, concordo totalmente' : '1, discordo totalmente'
      await userEvent.click(screen.getAllByLabelText(nota)[i])
    }
    await userEvent.click(screen.getByLabelText('Não'))
    await userEvent.click(screen.getByRole('button', { name: 'Enviar avaliação' }))

    await waitFor(() => expect(screen.getByRole('status')).toHaveTextContent('Avaliação enviada'))
    const [url, opcoes] = fetchMock.mock.calls[0]
    expect(url).toBe('/api/pedidos/7/avaliacao')
    expect(JSON.parse(opcoes!.body as string)).toEqual({
      sessaoId: 's1',
      respostas: [5, 1, 5, 1, 5, 1, 5, 1, 5, 1],
      precisouDeAjuda: false,
      comentario: null
    })
  })
})
