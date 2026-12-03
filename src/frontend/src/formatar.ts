export function formatarMoeda(valor: number): string {
  return valor.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' })
}

export function formatarQuantidade(quantidade: number, unidade: string): string {
  if (unidade === 'kg') {
    return `${quantidade.toLocaleString('pt-BR', { maximumFractionDigits: 2 })} kg`
  }
  return `${quantidade}x`
}

export function formatarDataHora(iso: string): string {
  return new Date(iso).toLocaleString('pt-BR', { dateStyle: 'short', timeStyle: 'short' })
}
