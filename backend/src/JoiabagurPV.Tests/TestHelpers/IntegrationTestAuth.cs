using System.Net.Http.Headers;
using System.Net.Http.Json;
using JoiabagurPV.Application.DTOs.Auth;
using Microsoft.AspNetCore.Mvc.Testing;

namespace JoiabagurPV.Tests.TestHelpers;

/// <summary>
/// Authenticated HTTP clients for API integration tests.
/// Login uses a throwaway client so the anonymous <see cref="HttpClient"/> used in tests is never cookie-authenticated.
/// </summary>
public static class IntegrationTestAuth
{
    public static async Task<HttpClient> CreateAuthenticatedClientAsync(
        WebApplicationFactory<Program> factory,
        string username,
        string password)
    {
        var loginClient = factory.CreateClient();
        var loginResponse = await loginClient.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { Username = username, Password = password });
        loginResponse.EnsureSuccessStatusCode();

        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        if (string.IsNullOrEmpty(login?.AccessToken))
        {
            throw new InvalidOperationException("Login response did not include an access token.");
        }

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return client;
    }
}