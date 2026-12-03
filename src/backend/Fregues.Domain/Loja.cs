namespace Fregues.Domain;

public record TaxaBairro(string Bairro, decimal Taxa);

public record Politica(string Titulo, string Texto, List<string>? PalavrasChave = null);

public record ResultadoFrete(bool Atende, string Bairro, decimal Taxa, string Mensagem);

public class Loja
{
    public string Nome { get; set; } = string.Empty;
    public string Bairro { get; set; } = string.Empty;
    public string Cidade { get; set; } = string.Empty;
    public string Whatsapp { get; set; } = string.Empty;
    public decimal PedidoMinimo { get; set; }
    public List<TaxaBairro> Frete { get; set; } = new();
    public List<Politica> Politicas { get; set; } = new();

    public ResultadoFrete CalcularFrete(string bairro)
    {
        var normalizado = string.Join(' ', Texto.Tokens(bairro, removerPalavrasVazias: false));
        if (normalizado.Length == 0 || Frete.Count == 0)
        {
            return new ResultadoFrete(false, bairro, 0, "Informe o bairro da entrega.");
        }

        var melhor = Frete
            .Select(f => (Taxa: f, Nota: NotaBairro(normalizado, string.Join(' ', Texto.Tokens(f.Bairro, removerPalavrasVazias: false)))))
            .OrderByDescending(x => x.Nota)
            .First();

        if (melhor.Nota < 0.8)
        {
            return new ResultadoFrete(false, bairro, 0,
                $"A loja não entrega em {bairro}. Bairros atendidos: {string.Join(", ", Frete.Select(f => f.Bairro))}.");
        }

        return new ResultadoFrete(true, melhor.Taxa.Bairro, melhor.Taxa.Taxa,
            $"Entrega em {melhor.Taxa.Bairro}: taxa de {Moeda.Formatar(melhor.Taxa.Taxa)}.");
    }

    public IReadOnlyList<Politica> BuscarPoliticas(string pergunta, int maximo = 2)
    {
        var tokens = Texto.Tokens(pergunta);
        if (tokens.Count == 0)
        {
            return Array.Empty<Politica>();
        }

        return Politicas
            .Select(p => (Politica: p, Nota: NotaPolitica(tokens, p)))
            .Where(x => x.Nota >= 1)
            .OrderByDescending(x => x.Nota)
            .Take(maximo)
            .Select(x => x.Politica)
            .ToList();
    }

    private static double NotaBairro(string consulta, string bairro)
    {
        if (consulta == bairro)
        {
            return 1.0;
        }

        if ($" {consulta} ".Contains($" {bairro} ") || (consulta.Length >= 5 && bairro.Contains(consulta)))
        {
            return 0.95;
        }

        return Texto.Similaridade(consulta, bairro);
    }

    private static double NotaPolitica(IReadOnlyList<string> tokens, Politica politica)
    {
        var principais = new HashSet<string>(Texto.Tokens(politica.Titulo));
        foreach (var chave in politica.PalavrasChave ?? new List<string>())
        {
            foreach (var token in Texto.Tokens(chave))
            {
                principais.Add(token);
            }
        }

        var corpo = new HashSet<string>(Texto.Tokens(politica.Texto));
        var nota = 0.0;

        foreach (var token in tokens)
        {
            if (principais.Contains(token))
            {
                nota += 2;
            }
            else if (corpo.Contains(token))
            {
                nota += 1;
            }
            else if (Parecido(token, principais))
            {
                nota += 1.5;
            }
            else if (Parecido(token, corpo))
            {
                nota += 0.5;
            }
        }

        return nota;
    }

    private static bool Parecido(string token, IEnumerable<string> candidatos) =>
        token.Length >= 4 && candidatos.Any(c =>
            c.Length >= 4
            && ((c.StartsWith(token, StringComparison.Ordinal) || token.StartsWith(c, StringComparison.Ordinal)) && Math.Abs(c.Length - token.Length) <= 2
                || (token.Length >= 5 && Texto.Similaridade(token, c) >= 0.8)));
}
