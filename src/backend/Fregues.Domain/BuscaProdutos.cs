namespace Fregues.Domain;

public record ResultadoBusca(Produto Produto, double Pontuacao, bool CobreTodosOsTermos = false);

public static class BuscaProdutos
{
    private const double CoberturaMinima = 0.6;
    private const double SimilaridadeMinima = 0.75;
    private const int TamanhoMinimoParaErroDeDigitacao = 5;
    private const double CorrespondenciaPorTermo = 0.8;

    public static IReadOnlyList<ResultadoBusca> Buscar(IEnumerable<Produto> produtos, string termo, int maximo = 5)
    {
        var tokensBusca = Texto.Tokens(termo);
        if (tokensBusca.Count == 0)
        {
            return Array.Empty<ResultadoBusca>();
        }

        var termoComBordas = $" {string.Join(' ', tokensBusca)} ";
        var resultados = new List<ResultadoBusca>();

        foreach (var produto in produtos.Where(p => p.Ativo))
        {
            var tokensProduto = TokensDoProduto(produto);
            var soma = 0.0;
            var menor = 1.0;

            foreach (var token in tokensBusca)
            {
                var nota = MelhorCorrespondencia(token, tokensProduto);
                soma += nota;
                menor = Math.Min(menor, nota);
            }

            var cobertura = soma / tokensBusca.Count;
            if (cobertura < CoberturaMinima)
            {
                continue;
            }

            var bonusApelido = produto.Apelidos
                .Select(a => string.Join(' ', Texto.Tokens(a)))
                .Any(a => a.Length > 0 && termoComBordas.Contains($" {a} ", StringComparison.Ordinal))
                ? 0.15
                : 0.0;

            resultados.Add(new ResultadoBusca(produto, Math.Round(cobertura + bonusApelido, 4), menor >= CorrespondenciaPorTermo));
        }

        return resultados
            .OrderByDescending(r => r.Pontuacao)
            .ThenByDescending(r => r.Produto.TemEstoque)
            .ThenBy(r => r.Produto.Nome.Length)
            .ThenBy(r => r.Produto.Id)
            .Take(maximo)
            .ToList();
    }

    private static HashSet<string> TokensDoProduto(Produto produto)
    {
        var tokens = new HashSet<string>(StringComparer.Ordinal);
        foreach (var token in Texto.Tokens($"{produto.Nome} {produto.Marca}", removerPalavrasVazias: false))
        {
            tokens.Add(token);
        }

        foreach (var apelido in produto.Apelidos)
        {
            foreach (var token in Texto.Tokens(apelido, removerPalavrasVazias: false))
            {
                tokens.Add(token);
            }
        }

        return tokens;
    }

    private static double MelhorCorrespondencia(string token, HashSet<string> tokensProduto)
    {
        if (tokensProduto.Contains(token))
        {
            return 1.0;
        }

        if (token.Any(char.IsDigit))
        {
            return 0.0;
        }

        var melhor = 0.0;
        foreach (var candidato in tokensProduto)
        {
            if (candidato.Any(char.IsDigit))
            {
                continue;
            }

            var nota = 0.0;
            if (token.Length >= 3 && candidato.StartsWith(token, StringComparison.Ordinal))
            {
                nota = 0.9;
            }
            else if (candidato.Length >= 4
                     && token.StartsWith(candidato, StringComparison.Ordinal)
                     && token.Length - candidato.Length <= 2)
            {
                nota = 0.85;
            }
            else if (token.Length >= TamanhoMinimoParaErroDeDigitacao && candidato.Length >= TamanhoMinimoParaErroDeDigitacao - 1)
            {
                var similaridade = Texto.Similaridade(token, candidato);
                nota = similaridade >= SimilaridadeMinima ? similaridade : 0.0;
            }

            if (nota > melhor)
            {
                melhor = nota;
            }
        }

        return melhor;
    }
}
