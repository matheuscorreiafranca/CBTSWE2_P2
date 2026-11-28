using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Catalogo.Api;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<CatalogoDb>(o => o.UseSqlite(builder.Configuration.GetConnectionString("Catalogo") ?? "Data Source=catalogo.db"));
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
// Development key is ephemeral. Set Jwt:Key for persistent tokens / production.
var key = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(key))
{
    if (!builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing"))
        throw new InvalidOperationException("Configure Jwt__Key com pelo menos 32 caracteres.");
    key = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64));
}
if (Encoding.UTF8.GetByteCount(key) < 32) throw new InvalidOperationException("Jwt__Key precisa de pelo menos 32 bytes.");
builder.Services.AddSingleton(new JwtSettings(key));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = "Catalogo.Api", ValidateAudience = true, ValidAudience = "Catalogo.Clients",
        ValidateLifetime = true, ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        ClockSkew = TimeSpan.FromSeconds(5)
    };
    o.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var db = context.HttpContext.RequestServices.GetRequiredService<CatalogoDb>();
            var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(id, out var userId) || !await db.Usuarios.AnyAsync(x => x.Id == userId && x.Status))
                context.Fail("Usuário inativo ou excluído.");
        }
    };
});
builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "Catálogo · Prova II", Version = "v1", Description = "Usuários no Desktop e produtos no Website. Todas as operações exigem JWT de usuário ativo. Auditoria é atribuída pela API." });
    o.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "Catalogo.Api.xml"));
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" });
    o.AddSecurityRequirement(new OpenApiSecurityRequirement { [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = Array.Empty<string>() });
});
var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CatalogoDb>();
    db.Database.Migrate();
    // Idempotent bootstrap only when the database has no users. No product fixtures.
    if (!db.Usuarios.Any() && (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Seed:Enabled")))
    {
        var user = new Usuario { Nome = "admin", Status = true };
        user.Senha = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>().HashPassword(user, app.Configuration["Seed:Password"] ?? "Catalogo@2026");
        db.Usuarios.Add(user);
        db.SaveChanges();
    }
}
app.Run();
public record JwtSettings(string Key);
public partial class Program { }
