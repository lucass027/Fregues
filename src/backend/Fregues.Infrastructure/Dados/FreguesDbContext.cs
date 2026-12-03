using Fregues.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Fregues.Infrastructure.Dados;

public class FreguesDbContext : DbContext
{
    public FreguesDbContext(DbContextOptions<FreguesDbContext> options) : base(options)
    {
    }

    public DbSet<Produto> Produtos => Set<Produto>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<RegistroSessao> Sessoes => Set<RegistroSessao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Produto>(produto =>
        {
            produto.ToTable("produtos");
            produto.HasKey(p => p.Id);
            produto.Property(p => p.Id).ValueGeneratedNever();
            produto.Property(p => p.Nome).HasMaxLength(120);
            produto.Property(p => p.Marca).HasMaxLength(60);
            produto.Property(p => p.Categoria).HasMaxLength(60);
            produto.Property(p => p.Unidade).HasMaxLength(20);
            produto.Property(p => p.Preco).HasPrecision(10, 2);
            produto.Property(p => p.Estoque).HasPrecision(10, 2);
            produto.Ignore(p => p.VendidoPorQuilo);
            produto.Ignore(p => p.TemEstoque);
        });

        modelBuilder.Entity<Pedido>(pedido =>
        {
            pedido.ToTable("pedidos");
            pedido.HasKey(p => p.Id);
            pedido.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
            pedido.Property(p => p.FormaPagamento).HasConversion<string>().HasMaxLength(20);
            pedido.Property(p => p.Subtotal).HasPrecision(10, 2);
            pedido.Property(p => p.TaxaEntrega).HasPrecision(10, 2);
            pedido.Property(p => p.Total).HasPrecision(10, 2);
            pedido.Property(p => p.TrocoPara).HasPrecision(10, 2);
            pedido.Property(p => p.NomeCliente).HasMaxLength(80);
            pedido.Property(p => p.Telefone).HasMaxLength(20);
            pedido.Property(p => p.Endereco).HasMaxLength(200);
            pedido.Property(p => p.Bairro).HasMaxLength(60);
            pedido.Property(p => p.Observacao).HasMaxLength(300);
            pedido.HasMany(p => p.Itens).WithOne().HasForeignKey("PedidoId").OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ItemPedido>(item =>
        {
            item.ToTable("itens_pedido");
            item.HasKey(i => i.Id);
            item.Property(i => i.Nome).HasMaxLength(120);
            item.Property(i => i.Unidade).HasMaxLength(20);
            item.Property(i => i.PrecoUnitario).HasPrecision(10, 2);
            item.Property(i => i.Quantidade).HasPrecision(10, 2);
            item.Property(i => i.Total).HasPrecision(10, 2);
        });

        modelBuilder.Entity<RegistroSessao>(sessao =>
        {
            sessao.ToTable("sessoes");
            sessao.HasKey(s => s.Id);
            sessao.Property(s => s.FaixaEtaria).HasMaxLength(20);
            sessao.Property(s => s.ModeloLlm).HasMaxLength(60);
        });

        if (Database.IsSqlite())
        {
            foreach (var entidade in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var propriedade in entidade.ClrType.GetProperties()
                             .Where(p => p.PropertyType == typeof(DateTimeOffset) || p.PropertyType == typeof(DateTimeOffset?)))
                {
                    modelBuilder.Entity(entidade.Name).Property(propriedade.Name).HasConversion(new DateTimeOffsetToBinaryConverter());
                }
            }
        }
    }
}
