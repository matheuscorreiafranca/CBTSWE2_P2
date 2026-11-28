using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Catalogo.Desktop;
public record Usuario(int Id, string Nome, bool Status)
{
    public string StatusDescricao => Status ? "Ativo" : "Inativo";
}
public record LoginResponse(string Token, DateTime ExpiresAt, Usuario Usuario);
public class SessionExpiredException : Exception { }
public sealed class ApiClient
{
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(15) };
    public void Configure(string url) => http.BaseAddress = new Uri(url.TrimEnd('/') + "/");
    public void Token(string? token) => http.DefaultRequestHeaders.Authorization = token == null ? null : new AuthenticationHeaderValue("Bearer", token);
    public async Task<T?> Request<T>(HttpMethod method, string path, object? body = null)
    {
        using var message = new HttpRequestMessage(method, path);
        if (body != null) message.Content = JsonContent.Create(body);
        using var response = await http.SendAsync(message);
        if (response.StatusCode == HttpStatusCode.Unauthorized) throw new SessionExpiredException();
        if (!response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            var detail = "Não foi possível concluir a operação.";
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("detail", out var d)) detail = d.GetString() ?? detail;
                else if (doc.RootElement.TryGetProperty("errors", out var errors)) detail = string.Join("\n", errors.EnumerateObject().SelectMany(x => x.Value.EnumerateArray().Select(v => v.GetString())));
            }
            catch (JsonException) { }
            throw new InvalidOperationException(detail);
        }
        return response.StatusCode == HttpStatusCode.NoContent ? default : await response.Content.ReadFromJsonAsync<T>();
    }
}
