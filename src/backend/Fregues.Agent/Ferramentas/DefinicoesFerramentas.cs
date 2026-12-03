using Fregues.Agent.Llm;

namespace Fregues.Agent.Ferramentas;

public static class DefinicoesFerramentas
{
    public const string BuscarProdutos = "buscar_produtos";
    public const string ConsultarProduto = "consultar_produto";
    public const string AdicionarItem = "adicionar_item";
    public const string RemoverItem = "remover_item";
    public const string AlterarQuantidade = "alterar_quantidade";
    public const string VerCarrinho = "ver_carrinho";
    public const string CalcularFrete = "calcular_frete";
    public const string ConsultarPoliticas = "consultar_politicas";
    public const string ConfirmarPedido = "confirmar_pedido";

    private const string SemParametros = """{"type":"object","properties":{}}""";

    public static readonly IReadOnlyList<DefinicaoFerramenta> Todas = new[]
    {
        new DefinicaoFerramenta(
            BuscarProdutos,
            "Busca até 5 produtos do catálogo pelo nome, marca ou apelido, tolerando erros de digitação. Retorna id, nome, preço, unidade e estoque; correspondenciaExata indica o único produto que combina com todos os termos; alternativasDisponiveis traz substitutos com estoque quando o pedido está em falta.",
            """{"type":"object","properties":{"termo":{"type":"string","description":"Produto como o cliente escreveu, sem a quantidade. Ex.: arroz 5 kg, coca 2 litros"}},"required":["termo"]}"""),
        new DefinicaoFerramenta(
            ConsultarProduto,
            "Consulta preço e estoque atuais de um produto pelo id.",
            """{"type":"object","properties":{"produto_id":{"type":"integer"}},"required":["produto_id"]}"""),
        new DefinicaoFerramenta(
            AdicionarItem,
            "Soma a quantidade de um produto ao carrinho, validando o estoque. Use o id retornado por buscar_produtos. Para mudar a quantidade de um item que já está no carrinho, use alterar_quantidade.",
            """{"type":"object","properties":{"produto_id":{"type":"integer"},"quantidade":{"type":"number","description":"Unidades inteiras; para produtos por kg, quilos em múltiplos de 0,25"}},"required":["produto_id","quantidade"]}"""),
        new DefinicaoFerramenta(
            AlterarQuantidade,
            "Define a quantidade total de um produto no carrinho, por exemplo quando o cliente diz 'na verdade quero 3'. Quantidade 0 remove o item.",
            """{"type":"object","properties":{"produto_id":{"type":"integer"},"quantidade":{"type":"number","description":"Quantidade total desejada"}},"required":["produto_id","quantidade"]}"""),
        new DefinicaoFerramenta(
            RemoverItem,
            "Remove um produto inteiro do carrinho.",
            """{"type":"object","properties":{"produto_id":{"type":"integer"}},"required":["produto_id"]}"""),
        new DefinicaoFerramenta(
            VerCarrinho,
            "Mostra os itens do carrinho, subtotal, taxa de entrega e total calculados pela loja. Use antes de pedir a confirmação.",
            SemParametros),
        new DefinicaoFerramenta(
            CalcularFrete,
            "Verifica se a loja entrega no bairro e define a taxa de entrega do carrinho.",
            """{"type":"object","properties":{"bairro":{"type":"string"}},"required":["bairro"]}"""),
        new DefinicaoFerramenta(
            ConsultarPoliticas,
            "Busca nas regras da loja: horário, pagamento, área e prazo de entrega, pedido mínimo, trocas, bebidas alcoólicas e contato.",
            """{"type":"object","properties":{"pergunta":{"type":"string"}},"required":["pergunta"]}"""),
        new DefinicaoFerramenta(
            ConfirmarPedido,
            "Fecha o pedido depois que o cliente viu o resumo e confirmou de forma explícita. A tela pede nome, telefone e endereço depois.",
            SemParametros)
    };
}
