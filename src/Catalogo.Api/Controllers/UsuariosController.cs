using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Catalogo.Api.Controllers;

[ApiController, Authorize, Route("api/usuarios")]
public class UsuariosController(CatalogoDb db, IPasswordHasher<Usuario> hasher) : ControllerBase
{
    /// <summary>Lista usuários, com busca por nome e filtro de status. Nunca retorna senhas.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<UsuarioResponse>>> List(string? search, bool? status) =>
        Ok(await db.Usuarios.AsNoTracking().Where(x => (search == null || x.Nome.Contains(search)) && (status == null || x.Status == status))
            .OrderBy(x => x.Nome).Select(x => new UsuarioResponse(x.Id, x.Nome, x.Status)).ToListAsync());

    /// <summary>Consulta um usuário por Id.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UsuarioResponse>> Get(int id)
    {
        var x = await db.Usuarios.FindAsync(id);
        return x is null ? NotFound() : Ok(new UsuarioResponse(x.Id, x.Nome, x.Status));
    }

    /// <summary>Cadastra usuário com nome único e senha de 8 a 128 caracteres, armazenada com PBKDF2.</summary>
    [HttpPost]
    public async Task<IActionResult> Create(UsuarioRequest request)
    {
        var nome = request.Nome.Trim();
        if (nome.Length < 2 || string.IsNullOrWhiteSpace(request.Senha)) return Problem(statusCode: 400, detail: "Informe nome e senha válidos.");
        if (await db.Usuarios.AnyAsync(x => x.Nome == nome)) return Problem(statusCode: 409, detail: "Já existe um usuário com este nome.");
        var user = new Usuario { Nome = nome, Status = request.Status };
        user.Senha = hasher.HashPassword(user, request.Senha);
        db.Usuarios.Add(user);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { return Problem(statusCode: 409, detail: "Nome de usuário já cadastrado."); }
        return CreatedAtAction(nameof(Get), new { id = user.Id }, new UsuarioResponse(user.Id, user.Nome, user.Status));
    }

    /// <summary>Atualiza nome, senha opcional e status. Não permite inativar a própria sessão.</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UsuarioUpdateRequest request)
    {
        var user = await db.Usuarios.FindAsync(id);
        if (user is null) return NotFound();
        if (!request.Status && IsSelf(id)) return Problem(statusCode: 409, detail: "Use outro usuário ativo para inativar sua conta.");
        var nome = request.Nome.Trim();
        if (nome.Length < 2 || (request.Senha != null && string.IsNullOrWhiteSpace(request.Senha))) return Problem(statusCode: 400, detail: "Nome ou senha inválidos.");
        if (await db.Usuarios.AnyAsync(x => x.Id != id && x.Nome == nome)) return Problem(statusCode: 409, detail: "Nome de usuário já cadastrado.");
        user.Nome = nome;
        user.Status = request.Status;
        if (request.Senha != null) user.Senha = hasher.HashPassword(user, request.Senha);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { return Problem(statusCode: 409, detail: "Nome de usuário já cadastrado."); }
        return NoContent();
    }

    /// <summary>Ativa ou inativa um usuário. Tokens de inativos são rejeitados imediatamente.</summary>
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> Status(int id, StatusRequest request)
    {
        var user = await db.Usuarios.FindAsync(id);
        if (user is null) return NotFound();
        if (!request.Status && IsSelf(id)) return Problem(statusCode: 409, detail: "Use outro usuário ativo para inativar sua conta.");
        user.Status = request.Status;
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Exclui usuário sem vínculos. Retorna 409 se houver produtos associados ou for a própria conta.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await db.Usuarios.FindAsync(id);
        if (user is null) return NotFound();
        if (IsSelf(id)) return Problem(statusCode: 409, detail: "Não é permitido excluir sua própria conta.");
        if (await db.Produtos.AnyAsync(x => x.IdUsuarioCadastro == id || x.IdUsuarioUpdate == id))
            return Problem(statusCode: 409, detail: "Usuário vinculado a produtos. Inative-o para preservar a auditoria.");
        db.Usuarios.Remove(user);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { return Problem(statusCode: 409, detail: "Usuário vinculado a produtos. Inative-o."); }
        return NoContent();
    }
    private bool IsSelf(int id) => User.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString();
}
