import Chat from './chat/Chat'
import Painel from './painel/Painel'

export default function App() {
  const ehPainel = window.location.pathname.startsWith('/painel')
  return ehPainel ? <Painel /> : <Chat />
}
