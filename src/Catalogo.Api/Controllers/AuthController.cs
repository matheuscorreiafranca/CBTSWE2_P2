using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Catalogo.Api.Controllers;

[ApiController, Route("api/auth")]
public class AuthController(CatalogoDb db, IPasswordHasher<Usuario> hasher, JwtSettings settings) : ControllerBase
{
    /// <summary>Autentica por nome e senha. Rejeita credenciais incorretas e usuários inativos.</summary>
    [HttpPost("login"), AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK), ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await db.Usuarios.SingleOrDefaultAsync(x => x.Nome == request.Nome.Trim());
        if (user is null || !user.Status || hasher.VerifyHashedPassword(user, user.Senha, request.Senha) == PasswordVerificationResult.Failed)
            return Problem(statusCode: 401, title: "Acesso não autorizado", detail: "Nome ou senha inválidos, ou usuário inativo.");
        var expires = DateTime.UtcNow.AddHours(2);
        var jwt = new JwtSecurityToken("Catalogo.Api", "Catalogo.Clients",
            [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.Nome)],
            expires: expires, signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key)), SecurityAlgorithms.HmacSha256));
        return Ok(new { token = new JwtSecurityTokenHandler().WriteToken(jwt), expiresAt = expires, usuario = new UsuarioResponse(user.Id, user.Nome, user.Status) });
    }

    /// <summary>Consulta a sessão atual e verifica se o usuário continua ativo.</summary>
    [HttpGet("me"), Authorize]
    public async Task<ActionResult<UsuarioResponse>> Me()
    {
        var user = await db.Usuarios.SingleAsync(x => x.Id == int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
        return new UsuarioResponse(user.Id, user.Nome, user.Status);
    }
}
