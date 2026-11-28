using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Catalogo.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Catalogo.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public string DatabasePath { get; } = Path.Combine(Path.GetTempPath(), $"catalogo-test-{Guid.NewGuid():N}.db");
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:Catalogo"] = $"Data Source={DatabasePath}", ["Seed:Enabled"] = "true", ["Jwt:Key"] = "integration-test-key-with-at-least-32-characters" }));
    }
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "", "-wal", "-shm" }) if (File.Exists(DatabasePath + suffix)) File.Delete(DatabasePath + suffix);
    }
}

public sealed class ApiTests : IDisposable
{
    private readonly ApiFactory factory = new();
    private readonly HttpClient client;
    public ApiTests() { client = factory.CreateClient(); }
    public void Dispose() { client.Dispose(); factory.Dispose(); }
    private async Task Login(string nome = "admin", string senha = "Catalogo@2026")
    {
        var r = await client.PostAsJsonAsync("/api/auth/login", new { nome, senha });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var json = await r.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", json.GetProperty("token").GetString());
    }
    private async Task<int> CreateUser(string nome = "operador", bool status = true)
    {
        var r = await client.PostAsJsonAsync("/api/usuarios", new { nome, senha = "Operador@2026", status });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        Assert.NotNull(r.Headers.Location);
        return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }
    private async Task<int> CreateProduct()
    {
        var r = await client.PostAsJsonAsync("/api/produtos", new { nome = "Monitor", preco = 999.90, status = true, idUsuarioCadastro = 999, idUsuarioUpdate = 999 });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        Assert.NotNull(r.Headers.Location);
        return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    [Fact] public async Task ProtectedRoutesRejectAnonymousAndInvalidCredentials()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/produtos")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/usuarios")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", new { nome = "admin", senha = "errada" })).StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid.jwt.token");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/produtos")).StatusCode);
    }

    [Fact] public async Task UserCrudFiltersHashAndUniqueName()
    {
        await Login(); var id = await CreateUser();
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/usuarios", new { nome = "OPERADOR", senha = "Operador@2026", status = true })).StatusCode);
        var get = await client.GetStringAsync($"/api/usuarios/{id}"); Assert.DoesNotContain("senha", get.ToLowerInvariant());
        using (var scope = factory.Services.CreateScope())
        {
            var user = await scope.ServiceProvider.GetRequiredService<CatalogoDb>().Usuarios.FindAsync(id);
            Assert.NotEqual("Operador@2026", user!.Senha);
            Assert.True(user.Senha.Length > 60);
        }
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/usuarios/{id}", new { nome = "operador editado", senha = (string?)null, status = true })).StatusCode);
        await Login("operador editado", "Operador@2026"); await Login();
        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsJsonAsync($"/api/usuarios/{id}/status", new { status = false })).StatusCode);
        var list = await client.GetFromJsonAsync<JsonElement>("/api/usuarios?search=operador&status=false"); Assert.Single(list.EnumerateArray());
        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsJsonAsync($"/api/usuarios/{id}/status", new { status = true })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/usuarios/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/usuarios/{id}")).StatusCode);
    }

    [Fact] public async Task ProductCrudAuditsDifferentUserAndStatusPreservesCreator()
    {
        await Login(); var user = await CreateUser(); var id = await CreateProduct();
        var p = await client.GetFromJsonAsync<JsonElement>($"/api/produtos/{id}");
        Assert.Equal(1, p.GetProperty("idUsuarioCadastro").GetInt32()); Assert.Equal(1, p.GetProperty("idUsuarioUpdate").GetInt32());
        await Login("operador", "Operador@2026");
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/produtos/{id}", new { nome = "Monitor atualizado", preco = 1299.50, status = true, idUsuarioCadastro = user })).StatusCode);
        p = await client.GetFromJsonAsync<JsonElement>($"/api/produtos/{id}");
        Assert.Equal(1, p.GetProperty("idUsuarioCadastro").GetInt32()); Assert.Equal(user, p.GetProperty("idUsuarioUpdate").GetInt32());
        await Login();
        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsJsonAsync($"/api/produtos/{id}/status", new { status = false })).StatusCode);
        p = await client.GetFromJsonAsync<JsonElement>($"/api/produtos/{id}"); Assert.False(p.GetProperty("status").GetBoolean());
        Assert.Equal(1, p.GetProperty("idUsuarioCadastro").GetInt32()); Assert.Equal(1, p.GetProperty("idUsuarioUpdate").GetInt32());
        Assert.Single((await client.GetFromJsonAsync<JsonElement>("/api/produtos?search=atualizado&status=false")).EnumerateArray());
        Assert.Empty((await client.GetFromJsonAsync<JsonElement>("/api/produtos?status=true")).EnumerateArray());
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/produtos/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/produtos/{id}")).StatusCode);
    }

    [Fact] public async Task InactivationRevokesExistingTokenAndReactivationRestoresLogin()
    {
        await Login(); var id = await CreateUser();
        await Login("operador", "Operador@2026"); var token = client.DefaultRequestHeaders.Authorization;
        await Login(); Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsJsonAsync($"/api/usuarios/{id}/status", new { status = false })).StatusCode);
        client.DefaultRequestHeaders.Authorization = token;
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/produtos")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", new { nome = "operador", senha = "Operador@2026" })).StatusCode);
        await Login(); await client.PatchAsJsonAsync($"/api/usuarios/{id}/status", new { status = true }); await Login("operador", "Operador@2026");
    }

    [Fact] public async Task ValidationMissingResourcesAndSelfProtection()
    {
        await Login();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/produtos", new { nome = " ", preco = -1 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/usuarios", new { nome = "nome", senha = "123" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/produtos", new { nome = "x", preco = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync("/api/usuarios/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PatchAsJsonAsync("/api/usuarios/1/status", new { status = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync("/api/usuarios/1", new { nome = "admin", status = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync("/api/produtos/999", new { nome = "Produto", preco = 10 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PatchAsJsonAsync("/api/usuarios/999/status", new { status = true })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync("/api/produtos/999")).StatusCode);
    }

    [Fact] public async Task ForeignKeysPreserveAuditAndDatabaseActuallyPersists()
    {
        await Login(); var user = await CreateUser(); await Login("operador", "Operador@2026"); var id = await CreateProduct(); await Login();
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync($"/api/usuarios/{user}")).StatusCode);
        // A separate context/connection reads the migrated SQLite file, without a mock provider.
        await using var db = new CatalogoDb(new DbContextOptionsBuilder<CatalogoDb>().UseSqlite($"Data Source={factory.DatabasePath}").Options);
        var p = await db.Produtos.SingleAsync(x => x.Id == id); Assert.Equal(user, p.IdUsuarioCadastro);
        Assert.True(await db.Database.GetAppliedMigrationsAsync().ContinueWith(t => t.Result.Any()));
        Assert.Equal(2, (await db.Database.SqlQueryRaw<int>("SELECT count(*) AS Value FROM pragma_foreign_key_list('Produto')").ToListAsync())[0]);
    }

    [Fact] public async Task SwaggerDocumentsBothCrudResources()
    {
        var swagger = await client.GetStringAsync("/swagger/v1/swagger.json");
        Assert.Contains("/api/usuarios/{id}", swagger); Assert.Contains("/api/produtos/{id}/status", swagger); Assert.Contains("Bearer", swagger);
    }
}
