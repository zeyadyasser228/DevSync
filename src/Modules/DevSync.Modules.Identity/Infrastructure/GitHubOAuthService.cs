using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DevSync.Modules.Identity.Infrastructure;

public interface IGitHubOAuthService
{
    Task<GitHubUserDto?> GetUserFromOAuthCodeAsync(string code, CancellationToken cancellationToken = default);
}

public class GitHubUserDto
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
}

public class GitHubOAuthService : IGitHubOAuthService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GitHubOAuthService> _logger;

    public GitHubOAuthService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<GitHubOAuthService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<GitHubUserDto?> GetUserFromOAuthCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        var clientId = _configuration["GitHub:ClientId"] ?? "placeholder-client-id";
        var clientSecret = _configuration["GitHub:ClientSecret"] ?? "placeholder-client-secret";

        // 1. Request access token using OAuth authorization code
        var tokenRequest = new HttpRequestMessage(HttpMethod.Post, "https://github.com/login/oauth/access_token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret,
                ["code"] = code
            })
        };
        tokenRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var tokenResponse = await _httpClient.SendAsync(tokenRequest, cancellationToken);
        if (!tokenResponse.IsSuccessStatusCode)
        {
            _logger.LogError("Failed to exchange OAuth code for token. Status: {Status}", tokenResponse.StatusCode);
            return null;
        }

        var tokenData = await tokenResponse.Content.ReadFromJsonAsync<GitHubTokenResponse>(cancellationToken: cancellationToken);
        if (string.IsNullOrEmpty(tokenData?.AccessToken))
        {
            _logger.LogError("Access token was empty in GitHub response.");
            return null;
        }

        // 2. Fetch user profile from GitHub
        var userRequest = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/user");
        userRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenData.AccessToken);
        userRequest.Headers.UserAgent.Add(new ProductInfoHeaderValue("DevSync-SaaS", "1.0"));

        var userResponse = await _httpClient.SendAsync(userRequest, cancellationToken);
        if (!userResponse.IsSuccessStatusCode)
        {
            _logger.LogError("Failed to fetch user profile from GitHub. Status: {Status}", userResponse.StatusCode);
            return null;
        }

        var githubUser = await userResponse.Content.ReadFromJsonAsync<GitHubUserApiResponse>(cancellationToken: cancellationToken);
        if (githubUser == null)
        {
            return null;
        }

        var email = githubUser.Email;

        // 3. Fallback: Fetch email from user/emails endpoint if public profile email is null/private
        if (string.IsNullOrEmpty(email))
        {
            var emailsRequest = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/user/emails");
            emailsRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenData.AccessToken);
            emailsRequest.Headers.UserAgent.Add(new ProductInfoHeaderValue("DevSync-SaaS", "1.0"));

            var emailsResponse = await _httpClient.SendAsync(emailsRequest, cancellationToken);
            if (emailsResponse.IsSuccessStatusCode)
            {
                var emailsList = await emailsResponse.Content.ReadFromJsonAsync<List<GitHubEmailApiResponse>>(cancellationToken: cancellationToken);
                var primaryEmail = emailsList?.FirstOrDefault(e => e.Primary && e.Verified)?.Email ??
                                   emailsList?.FirstOrDefault(e => e.Primary)?.Email;
                if (!string.IsNullOrEmpty(primaryEmail))
                {
                    email = primaryEmail;
                }
            }
        }

        if (string.IsNullOrEmpty(email))
        {
            _logger.LogError("Could not retrieve a valid email address for GitHub user {User}", githubUser.Login);
            return null;
        }

        return new GitHubUserDto
        {
            Id = githubUser.Id.ToString(),
            Username = githubUser.Login,
            Email = email,
            FullName = githubUser.Name ?? githubUser.Login
        };
    }

    private class GitHubTokenResponse
    {
        [System.Text.Json.Serialization.JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = string.Empty;
    }

    private class GitHubUserApiResponse
    {
        public long Id { get; set; }
        public string Login { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Name { get; set; }
    }

    private class GitHubEmailApiResponse
    {
        public string Email { get; set; } = string.Empty;
        public bool Primary { get; set; }
        public bool Verified { get; set; }
    }
}
