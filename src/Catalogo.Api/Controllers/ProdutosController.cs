using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Catalogo.Api.Controllers;

[ApiController, Authorize, Route("api/produtos")]
public class ProdutosController(CatalogoDb db) : ControllerBase
{
    private static IQueryable<ProdutoResponse> Project(IQueryable<Produto> query) => query.AsNoTracking().Select(x => new ProdutoResponse(x.Id, x.Nome, x.Preco, x.Status,
        x.IdUsuarioCadastro, x.IdUsuarioUpdate, x.UsuarioCadastro.Nome, x.UsuarioUpdate.Nome));
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Lista produtos com busca por nome e filtro opcional de status, incluindo responsáveis.</summary>
    [HttpGet]
    public async Task<IActionResult> List(string? search, bool? status) => Ok(await Project(db.Produtos
        .Where(x => (search == null || x.Nome.Contains(search)) && (status == null || x.Status == status)).OrderBy(x => x.Nome)).ToListAsync());

    /// <summary>Consulta um produto com sua auditoria.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var p = await Project(db.Produtos.Where(x => x.Id == id)).SingleOrDefaultAsync();
        return p is null ? NotFound() : Ok(p);
    }

    /// <summary>Cadastra produto. Ambos os responsáveis são definidos pelo usuário do JWT.</summary>
    [HttpPost]
    public async Task<IActionResult> Create(ProdutoRequest request)
    {
        if (!Valid(request)) return Problem(statusCode: 400, detail: "Informe nome válido e preço finito entre 0 e 99.999.999.");
        var p = new Produto { Nome = request.Nome.Trim(), Preco = request.Preco, Status = request.Status, IdUsuarioCadastro = UserId, IdUsuarioUpdate = UserId };
        db.Produtos.Add(p);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = p.Id }, await Project(db.Produtos.Where(x => x.Id == p.Id)).SingleAsync());
    }

    /// <summary>Atualiza produto preservando o criador e registrando o usuário atual como último editor.</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ProdutoRequest request)
    {
        var p = await db.Produtos.FindAsync(id);
        if (p is null) return NotFound();
        if (!Valid(request)) return Problem(statusCode: 400, detail: "Nome ou preço inválido.");
        p.Nome = request.Nome.Trim(); p.Preco = request.Preco; p.Status = request.Status; p.IdUsuarioUpdate = UserId;
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Ativa/inativa produto e registra o responsável pela alteração de status.</summary>
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> Status(int id, StatusRequest request)
    {
        var p = await db.Produtos.FindAsync(id);
        if (p is null) return NotFound();
        p.Status = request.Status; p.IdUsuarioUpdate = UserId;
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Exclui permanentemente um produto.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await db.Produtos.FindAsync(id);
        if (p is null) return NotFound();
        db.Produtos.Remove(p);
        await db.SaveChangesAsync();
        return NoContent();
    }
    private static bool Valid(ProdutoRequest r) => r.Nome.Trim().Length >= 2 && float.IsFinite(r.Preco) && r.Preco >= 0 && r.Preco <= 99999999;
}
