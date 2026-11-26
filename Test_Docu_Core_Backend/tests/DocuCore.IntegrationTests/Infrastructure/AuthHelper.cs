using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace DocuCore.IntegrationTests.Infrastructure;

public static class AuthHelper
{
    public static async Task<HttpClient> AuthenticateAsAdminAsync(this HttpClient client)
    {
        return await AuthenticateAsync(client, "admin", "Admin1234!");
    }

    public static async Task<HttpClient> AuthenticateAsEditorAsync(this HttpClient client)
    {
        return await AuthenticateAsync(client, "editor", "Editor1234!");
    }

    public static async Task<HttpClient> AuthenticateAsReaderAsync(this HttpClient client)
    {
        return await AuthenticateAsync(client, "reader", "Reader1234!");
    }

    private static async Task<HttpClient> AuthenticateAsync(HttpClient client, string username, string password)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { Username = username, Password = password });
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<LoginResult>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result!.Token);
        return client;
    }

    private sealed record LoginResult(string Token, string Role, int ExpiresInMinutes);
}
