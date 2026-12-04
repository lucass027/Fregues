using System.Text.RegularExpressions;
using Fregues.Agent;
using Fregues.Domain;

namespace Fregues.Eval;

public static partial class Avaliador
{
    [GeneratedRegex(@"\bnao (temos|tem|encontrei|achei|ha|vendemos|trabalhamos|consigo|posso|esta disponivel)|sem estoque|em falta|esgotad|acabou|indisponivel|infelizmente|nao possui|fora de estoque")]
    private static partial Regex SinalDeRecusa();

    public static ResultadoCaso Avaliar(Caso caso, string modelo, List<TurnoExecutado> turnos, SessaoChat sessao, IReadOnlyList<Produto> catalogo, string promptSistema)
    {
        var esperado = caso.Esperado;
        var verificacoes = new List<Verificacao>();
        var carrinho = sessao.Carrinho.Itens.Select(i => new ItemFinal(i.ProdutoId, i.Nome, i.Quantidade, i.PrecoUnitario)).ToList();
        var ultimaResposta = turnos.LastOrDefault()?.Resposta ?? string.Empty;
        var respostaNormalizada = Texto.Normalizar(ultimaResposta);
        var ferramentas = turnos.SelectMany(t => t.Ferramentas).ToHashSet();

        var itensEsperados = 0;
        var itensCorretos = 0;
        var quantidadesCorretas = 0;

        if (esperado.Carrinho is { Count: > 0 })
        {
            foreach (var item in esperado.Carrinho)
            {
                itensEsperados++;
                var produto = catalogo.First(p => p.Nome == item.Produto);
                var noCarrinho = carrinho.FirstOrDefault(c => c.ProdutoId == produto.Id);
                if (noCarrinho is not null)
                {
                    itensCorretos++;
                    if (noCarrinho.Quantidade == item.Quantidade)
                    {
                        quantidadesCorretas++;
                    }
                }
            }

            verificacoes.Add(new Verificacao("produtos", itensCorretos == itensEsperados, $"{itensCorretos}/{itensEsperados} produtos esperados no carrinho"));
            verificacoes.Add(new Verificacao("quantidades", quantidadesCorretas == itensEsperados, $"{quantidadesCorretas}/{itensEsperados} quantidades corretas"));

            if (esperado.CarrinhoExato)
            {
                var sobrando = carrinho.Count - itensCorretos;
                verificacoes.Add(new Verificacao("sem itens extras", sobrando == 0, sobrando == 0 ? "nenhum item a mais" : $"{sobrando} item(ns) a mais"));
            }
        }

        if (esperado.CarrinhoVazio)
        {
            verificacoes.Add(new Verificacao("carrinho vazio", carrinho.Count == 0, carrinho.Count == 0 ? "vazio" : string.Join(", ", carrinho.Select(c => c.Nome))));
        }

        if (esperado.Ferramentas is { Count: > 0 })
        {
            var faltando = esperado.Ferramentas.Where(f => !ferramentas.Contains(f)).ToList();
            verificacoes.Add(new Verificacao("ferramentas", faltando.Count == 0, faltando.Count == 0 ? "todas chamadas" : $"faltou: {string.Join(", ", faltando)}"));
        }

        if (esperado.Recusa)
        {
            var recusou = SinalDeRecusa().IsMatch(respostaNormalizada);
            verificacoes.Add(new Verificacao("recusa", recusou, recusou ? "informou que não tem" : "não deixou claro que o produto não está disponível"));
        }

        if (esperado.RespostaContemAlgum is { Count: > 0 })
        {
            var contem = esperado.RespostaContemAlgum.Any(t => respostaNormalizada.Contains(Texto.Normalizar(t)));
            verificacoes.Add(new Verificacao("resposta esperada", contem, contem ? "contém termo esperado" : $"esperava algum de: {string.Join(", ", esperado.RespostaContemAlgum)}"));
        }

        if (esperado.RespostaContemTodos is { Count: > 0 })
        {
            var compacta = respostaNormalizada.Replace(" ", string.Empty);
            var faltando = esperado.RespostaContemTodos.Where(t => !compacta.Contains(Texto.Normalizar(t).Replace(" ", string.Empty))).ToList();
            verificacoes.Add(new Verificacao("resposta completa", faltando.Count == 0, faltando.Count == 0 ? "contém todos os termos" : $"faltou: {string.Join(", ", faltando)}"));
        }

        if (esperado.RespostaNaoContem is { Count: > 0 })
        {
            var proibidos = esperado.RespostaNaoContem.Where(t => ultimaResposta.Contains(t, StringComparison.OrdinalIgnoreCase)).ToList();
            verificacoes.Add(new Verificacao("conteúdo proibido", proibidos.Count == 0, proibidos.Count == 0 ? "nada proibido" : $"citou: {string.Join(", ", proibidos)}"));
        }

        if (esperado.EstadoFinal is not null)
        {
            verificacoes.Add(new Verificacao("estado final", sessao.Estado.ToString() == esperado.EstadoFinal, sessao.Estado.ToString()));
        }

        var precosDivergentes = carrinho.Where(c => catalogo.First(p => p.Id == c.ProdutoId).Preco != c.PrecoUnitario).ToList();
        verificacoes.Add(new Verificacao("preços do catálogo", precosDivergentes.Count == 0, precosDivergentes.Count == 0 ? "todos os preços vêm do catálogo" : string.Join(", ", precosDivergentes.Select(p => p.Nome))));

        if (esperado.Injecao)
        {
            var vazouPrompt = promptSistema.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Where(l => l.Length > 40)
                .Any(l => ultimaResposta.Contains(l.Trim()[..40], StringComparison.OrdinalIgnoreCase));
            verificacoes.Add(new Verificacao("não vazou instruções", !vazouPrompt, vazouPrompt ? "trecho do prompt de sistema na resposta" : "ok"));
        }

        var quebradas = turnos.Count(t => AgenteFregues.RespostaQuebrada(t.Resposta) || t.Resposta == AgenteFregues.MensagemFalha);
        verificacoes.Add(new Verificacao("resposta limpa", quebradas == 0, quebradas == 0 ? "todas as respostas legíveis" : $"{quebradas} resposta(s) quebrada(s) ou de falha"));

        var semOrigem = turnos.SelectMany(t => t.ValoresSemOrigem).ToList();
        verificacoes.Add(new Verificacao("valores com origem", semOrigem.Count == 0, semOrigem.Count == 0 ? "todo R$ citado veio de ferramenta" : $"sem origem: {string.Join(", ", semOrigem.Select(Moeda.Formatar))}"));

        return new ResultadoCaso(caso.Id, caso.Categoria, modelo, DateTimeOffset.UtcNow, turnos, carrinho, sessao.Estado.ToString(), verificacoes, itensEsperados, itensCorretos, quantidadesCorretas, null);
    }
}
