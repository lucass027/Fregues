import { describe, expect, it } from 'vitest'
import { formatarMoeda, formatarQuantidade } from './formatar'

describe('formatar', () => {
  it('formata valores em reais', () => {
    expect(formatarMoeda(1234.5)).toMatch(/R\$\s1\.234,50/)
  })

  it('mostra quilos com vírgula e unidades com x', () => {
    expect(formatarQuantidade(1.5, 'kg')).toBe('1,5 kg')
    expect(formatarQuantidade(3, 'pacote')).toBe('3x')
  })
})
