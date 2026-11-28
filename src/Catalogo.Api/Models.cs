using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace Catalogo.Api;

public class Usuario
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    [JsonIgnore] public string Senha { get; set; } = "";
    public bool Status { get; set; } = true;
}

public class Produto
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public float Preco { get; set; }
    public bool Status { get; set; } = true;
    public int IdUsuarioCadastro { get; set; }
    public int IdUsuarioUpdate { get; set; }
    [JsonIgnore] public Usuario UsuarioCadastro { get; set; } = null!;
    [JsonIgnore] public Usuario UsuarioUpdate { get; set; } = null!;
}

public class CatalogoDb(DbContextOptions<CatalogoDb> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Produto> Produtos => Set<Produto>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Usuario>().ToTable("Usuario");
        b.Entity<Usuario>().Property(x => x.Nome).HasMaxLength(100).UseCollation("NOCASE");
        b.Entity<Usuario>().HasIndex(x => x.Nome).IsUnique();
        b.Entity<Produto>().ToTable("Produto", t => t.HasCheckConstraint("CK_Produto_Preco", "Preco >= 0 AND Preco <= 99999999"));
        b.Entity<Produto>().Property(x => x.Nome).HasMaxLength(150);
        b.Entity<Produto>().HasOne(x => x.UsuarioCadastro).WithMany().HasForeignKey(x => x.IdUsuarioCadastro).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Produto>().HasOne(x => x.UsuarioUpdate).WithMany().HasForeignKey(x => x.IdUsuarioUpdate).OnDelete(DeleteBehavior.Restrict);
    }
}

public record LoginRequest([Required, StringLength(100)] string Nome, [Required] string Senha);
public record UsuarioRequest([Required, StringLength(100, MinimumLength = 2)] string Nome,
    [Required, StringLength(128, MinimumLength = 8)] string Senha, bool Status = true);
public record UsuarioUpdateRequest([Required, StringLength(100, MinimumLength = 2)] string Nome,
    [StringLength(128, MinimumLength = 8)] string? Senha, bool Status);
public record ProdutoRequest([Required, StringLength(150, MinimumLength = 2)] string Nome,
    [Range(0, 99999999)] float Preco, bool Status = true);
public record StatusRequest(bool Status);
public record UsuarioResponse(int Id, string Nome, bool Status);
public record ProdutoResponse(int Id, string Nome, float Preco, bool Status, int IdUsuarioCadastro,
    int IdUsuarioUpdate, string UsuarioCadastro, string UsuarioUpdate);
