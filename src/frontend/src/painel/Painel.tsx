import { useCallback, useState, type FormEvent } from 'react'
import { api, ErroApi } from '../api'
import Estoque from './Estoque'
import IndicadoresPainel from './IndicadoresPainel'
import Pedidos from './Pedidos'

type Aba = 'pedidos' | 'estoque' | 'indicadores'

function lerToken(): string | null {
  try {
    return window.sessionStorage.getItem('fregues-painel')
  } catch {
    return null
  }
}

function gravarToken(token: string | null) {
  try {
    if (token) {
      window.sessionStorage.setItem('fregues-painel', token)
    } else {
      window.sessionStorage.removeItem('fregues-painel')
    }
  } catch {
    return
  }
}

export default function Painel() {
  const [token, setToken] = useState<string | null>(lerToken)
  const [senha, setSenha] = useState('')
  const [erro, setErro] = useState<string | null>(null)
  const [aba, setAba] = useState<Aba>('pedidos')

  async function entrar(evento: FormEvent) {
    evento.preventDefault()
    setErro(null)
    try {
      const resposta = await api.entrarNoPainel(senha)
      gravarToken(resposta.token)
      setToken(resposta.token)
    } catch (e) {
      setErro(e instanceof ErroApi ? e.message : 'Não foi possível entrar.')
    }
  }

  const sair = useCallback(() => {
    gravarToken(null)
    setToken(null)
  }, [])

  const aoExpirar = useCallback(() => {
    sair()
    setErro('Sua sessão expirou. Entre de novo.')
  }, [sair])

  if (!token) {
    return (
      <div className="pagina painel">
        <form className="login" onSubmit={entrar} aria-label="Entrar no painel">
          <h1>Painel do lojista</h1>
          <label>
            Senha
            <input type="password" value={senha} onChange={(e) => setSenha(e.target.value)} autoComplete="current-password" />
          </label>
          {erro && (
            <p className="erro" role="alert">
              {erro}
            </p>
          )}
          <button type="submit" className="botao-principal">
            Entrar
          </button>
        </form>
      </div>
    )
  }

  return (
    <div className="pagina painel">
      <header className="topo">
        <h1>Painel do lojista</h1>
        <button type="button" className="botao-secundario" onClick={sair}>
          Sair
        </button>
      </header>
      <nav className="abas" aria-label="Seções do painel">
        {(['pedidos', 'estoque', 'indicadores'] as Aba[]).map((item) => (
          <button key={item} type="button" aria-pressed={aba === item} onClick={() => setAba(item)}>
            {item === 'pedidos' ? 'Pedidos' : item === 'estoque' ? 'Estoque' : 'Indicadores'}
          </button>
        ))}
      </nav>
      {aba === 'pedidos' && <Pedidos token={token} aoExpirar={aoExpirar} />}
      {aba === 'estoque' && <Estoque token={token} aoExpirar={aoExpirar} />}
      {aba === 'indicadores' && <IndicadoresPainel token={token} aoExpirar={aoExpirar} />}
    </div>
  )
}
