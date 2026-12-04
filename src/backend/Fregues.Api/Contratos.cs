using Fregues.Domain;

namespace Fregues.Api;

public record RequisicaoChat(Guid? SessaoId, string Mensagem);

public record ItemCarrinhoDto(int ProdutoId, string Nome, decimal Quantidade, string Unidade, decimal PrecoUnitario, decimal Total);

public record CarrinhoDto(
    IReadOnlyList<ItemCarrinhoDto> Itens,
    decimal Subtotal,
    string? Bairro,
    decimal? TaxaEntrega,
    decimal? Total,
    decimal PedidoMinimo);

public record RespostaChat(Guid SessaoId, string Resposta, CarrinhoDto Carrinho, string Estado, bool ModoSimulado);

public record RequisicaoPedido(
    Guid SessaoId,
    string Nome,
    string Telefone,
    string Endereco,
    string Bairro,
    FormaPagamento FormaPagamento,
    decimal? TrocoPara,
    string? Observacao,
    string? FaixaEtaria);

public record RespostaPedido(int PedidoId, decimal Subtotal, decimal TaxaEntrega, decimal Total, string Status);

public record RequisicaoAvaliacao(Guid SessaoId, IReadOnlyList<int>? Respostas, bool PrecisouDeAjuda, string? Comentario);

public record RespostaAvaliacao(decimal Pontuacao);

public record ItemPedidoDto(string Nome, decimal Quantidade, string Unidade, decimal PrecoUnitario, decimal Total);

public record PedidoPainelDto(
    int Id,
    DateTimeOffset CriadoEm,
    string Status,
    string NomeCliente,
    string Telefone,
    string Endereco,
    string Bairro,
    string FormaPagamento,
    decimal? TrocoPara,
    string? Observacao,
    decimal Subtotal,
    decimal TaxaEntrega,
    decimal Total,
    IReadOnlyList<ItemPedidoDto> Itens);

public record RequisicaoLogin(string Senha);

public record RequisicaoStatus(StatusPedido Status);

public record RequisicaoProduto(decimal? Estoque, decimal? Preco, bool? Ativo);

public record ProdutoPainelDto(int Id, string Nome, string Categoria, string Unidade, decimal Preco, decimal Estoque, bool Ativo);

public record ErroDto(string Erro, IReadOnlyList<string>? Detalhes = null);
