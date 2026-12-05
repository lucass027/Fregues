using System.Text.RegularExpressions;

namespace Fregues.Domain;

public static class Confirmacao
{
    private static readonly string[] Expressoes =
    {
        "confirmo", "confirmar", "confirma", "confirmado", "pode fechar", "fechar o pedido", "fecha o pedido",
        "pode mandar", "manda ai", "pode enviar", "pode finalizar", "finalizar", "finaliza", "fechado",
        "pode ser", "isso mesmo", "ta certo", "esta certo", "tudo certo", "correto", "sim", "ok", "beleza",
        "pode confirmar", "fecha"
    };

    private static readonly string[] Negacoes =
    {
        "nao", "espera", "peraí", "perai", "ainda nao", "falta", "faltou", "mais um", "mais uma",
        "tira", "troca", "muda", "cancela", "esqueci"
    };

    public static bool EhConfirmacaoExplicita(string? mensagem)
    {
        var texto = $" {Texto.Normalizar(mensagem)} ";
        if (texto.Trim().Length == 0)
        {
            return false;
        }

        texto = Regex.Replace(texto, " nao (quero|preciso|precisa|vou querer|vou precisar|falta|tem)( de)?( mais)? nada ", " ");
        if (Negacoes.Any(n => texto.Contains($" {Texto.Normalizar(n)} ")))
        {
            return false;
        }

        return Expressoes.Any(e => texto.Contains($" {e} "));
    }
}
