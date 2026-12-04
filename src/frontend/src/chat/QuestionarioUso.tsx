import { useState, type FormEvent } from 'react'
import { api, ErroApi } from '../api'

interface Props {
  pedidoId: number
  sessaoId: string
}

export const frasesSus = [
  'Eu usaria este site com frequência.',
  'Achei o site mais complicado do que precisava ser.',
  'Achei o site fácil de usar.',
  'Eu precisaria da ajuda de alguém para conseguir usar este site.',
  'As partes do site funcionam bem juntas.',
  'Achei o site cheio de coisas sem sentido ou contraditórias.',
  'Acho que a maioria das pessoas aprenderia a usar este site rapidamente.',
  'Achei o site difícil e cansativo de usar.',
  'Me senti seguro usando o site.',
  'Precisei aprender muitas coisas antes de conseguir usar este site.'
]

const notas = [1, 2, 3, 4, 5]

function rotuloNota(nota: number): string {
  if (nota === 1) {
    return '1, discordo totalmente'
  }

  return nota === 5 ? '5, concordo totalmente' : String(nota)
}

function faltando(numeros: number[]): string {
  if (numeros.length === 1) {
    return `Faltou responder a frase ${numeros[0]}.`
  }

  return `Faltou responder as frases ${numeros.slice(0, -1).join(', ')} e ${numeros[numeros.length - 1]}.`
}

export default function QuestionarioUso({ pedidoId, sessaoId }: Props) {
  const [respostas, setRespostas] = useState<(number | null)[]>(() => frasesSus.map(() => null))
  const [precisouDeAjuda, setPrecisouDeAjuda] = useState<boolean | null>(null)
  const [comentario, setComentario] = useState('')
  const [erros, setErros] = useState<string[]>([])
  const [enviando, setEnviando] = useState(false)
  const [enviada, setEnviada] = useState(false)

  function marcar(indice: number, nota: number) {
    setRespostas((atuais) => atuais.map((resposta, i) => (i === indice ? nota : resposta)))
  }

  async function enviar(evento: FormEvent) {
    evento.preventDefault()
    const semResposta = respostas.flatMap((resposta, i) => (resposta === null ? [i + 1] : []))
    const problemas = [
      ...(semResposta.length > 0 ? [faltando(semResposta)] : []),
      ...(precisouDeAjuda === null ? ['Diga se você precisou de ajuda para fazer o pedido.'] : [])
    ]
    if (problemas.length > 0) {
      setErros(problemas)
      return
    }

    setEnviando(true)
    setErros([])
    try {
      await api.avaliar(pedidoId, {
        sessaoId,
        respostas: respostas as number[],
        precisouDeAjuda: precisouDeAjuda === true,
        comentario: comentario.trim() || null
      })
      setEnviada(true)
    } catch (erro) {
      if (erro instanceof ErroApi) {
        setErros(erro.detalhes.length > 0 ? erro.detalhes : [erro.message])
      } else {
        setErros(['Não foi possível enviar a avaliação.'])
      }
    } finally {
      setEnviando(false)
    }
  }

  if (enviada) {
    return (
      <p className="avaliacao-enviada" role="status">
        Avaliação enviada. Obrigado por ajudar a melhorar o site!
      </p>
    )
  }

  return (
    <form className="formulario questionario" onSubmit={enviar} aria-label="Avaliação do site">
      <h3>Como foi fazer o pedido?</h3>
      <p className="questionario-instrucao">
        Marque de 1 a 5 o quanto você concorda com cada frase: 1 é discordo totalmente e 5 é concordo totalmente. Leva uns 2 minutos
        e não pede seu nome.
      </p>

      {frasesSus.map((frase, indice) => (
        <fieldset key={frase} className="escala">
          <legend>
            {indice + 1}. {frase}
          </legend>
          <div className="escala-opcoes">
            {notas.map((nota) => (
              <label key={nota} className="escala-opcao">
                <input
                  type="radio"
                  name={`frase-${indice + 1}`}
                  value={nota}
                  checked={respostas[indice] === nota}
                  onChange={() => marcar(indice, nota)}
                  aria-label={rotuloNota(nota)}
                />
                <span aria-hidden="true">{nota}</span>
              </label>
            ))}
          </div>
          <div className="escala-extremos" aria-hidden="true">
            <span>Discordo totalmente</span>
            <span>Concordo totalmente</span>
          </div>
        </fieldset>
      ))}

      <fieldset>
        <legend>Você precisou da ajuda de alguém para fazer o pedido?</legend>
        <label className="opcao">
          <input type="radio" name="ajuda" checked={precisouDeAjuda === false} onChange={() => setPrecisouDeAjuda(false)} />
          Não
        </label>
        <label className="opcao">
          <input type="radio" name="ajuda" checked={precisouDeAjuda === true} onChange={() => setPrecisouDeAjuda(true)} />
          Sim
        </label>
      </fieldset>

      <label>
        Quer contar mais alguma coisa? (opcional)
        <textarea value={comentario} onChange={(e) => setComentario(e.target.value)} maxLength={500} rows={3} />
      </label>

      {erros.length > 0 && (
        <ul className="erros" role="alert">
          {erros.map((e) => (
            <li key={e}>{e}</li>
          ))}
        </ul>
      )}

      <button type="submit" className="botao-principal" disabled={enviando}>
        {enviando ? 'Enviando...' : 'Enviar avaliação'}
      </button>
    </form>
  )
}
