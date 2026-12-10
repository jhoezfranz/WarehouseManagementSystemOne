using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace WarehouseManagementSystemOne.Web.Services;

public class AuthStateProvider : AuthenticationStateProvider
{
    private readonly HttpClient _httpClient;
    private readonly IJSRuntime _jsRuntime;
    private readonly ILogger<AuthStateProvider> _logger;
    private AuthenticationState _cachedState = new(new ClaimsPrincipal(new ClaimsIdentity()));
    private bool _initialized = false;

    public AuthStateProvider(HttpClient httpClient, IJSRuntime jsRuntime, ILogger<AuthStateProvider> logger)
    {
        _httpClient = httpClient;
        _jsRuntime = jsRuntime;
        _logger = logger;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        // During prerendering, JS interop is not available
        // Return unauthenticated state and initialize later
        if (!_initialized)
        {
            try
            {
                // Try to access JS runtime - will fail during prerendering
                await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "auth_token");
                _initialized = true;
            }
            catch (InvalidOperationException)
            {
                // Prerendering - return anonymous state
                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
            }
        }

        return await InitializeAuthStateAsync();
    }

    private async Task<AuthenticationState> InitializeAuthStateAsync()
    {
        if (_cachedState.User.Identity?.IsAuthenticated == true)
        {
            return _cachedState;
        }

        try
        {
            var token = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "auth_token");
            var userJson = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "auth_user");

            if (!string.IsNullOrEmpty(token) && !string.IsNullOrEmpty(userJson))
            {
                var user = JsonSerializer.Deserialize<AuthUser>(userJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (user != null)
                {
                    var identity = new ClaimsIdentity(CreateClaims(user), "jwt");
                    var principal = new ClaimsPrincipal(identity);
                    _cachedState = new AuthenticationState(principal);
                    _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                    return _cachedState;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse cached auth state");
            await ClearAuthAsync();
        }

        _cachedState = new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
        return _cachedState;
    }

    public async Task<LoginResult> LoginAsync(LoginModel model)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("api/auth/login", model);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
                if (result != null && !string.IsNullOrEmpty(result.Token))
                {
                    // Store in localStorage
                    await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "auth_token", result.Token);
                    await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "auth_user", JsonSerializer.Serialize(result.User));
                    await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "auth_refresh_token", result.RefreshToken ?? "");

                    // Set default header
                    _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", result.Token);

                    // Update auth state
                    var identity = new ClaimsIdentity(CreateClaims(result.User), "jwt");
                    var principal = new ClaimsPrincipal(identity);
                    _cachedState = new AuthenticationState(principal);
                    NotifyAuthenticationStateChanged(Task.FromResult(_cachedState));

                    return new LoginResult { Success = true };
                }
            }

            var error = await response.Content.ReadAsStringAsync();
            return new LoginResult { Success = false, Error = error };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login failed");
            return new LoginResult { Success = false, Error = ex.Message };
        }
    }

    public async Task LogoutAsync()
    {
        await ClearAuthAsync();
        _cachedState = new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
        NotifyAuthenticationStateChanged(Task.FromResult(_cachedState));
    }

    private async Task ClearAuthAsync()
    {
        try
        {
            await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", "auth_token");
            await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", "auth_user");
            await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", "auth_refresh_token");
        }
        catch (InvalidOperationException)
        {
            // Ignore during prerendering
        }
        _httpClient.DefaultRequestHeaders.Authorization = null;
    }

    private static IEnumerable<Claim> CreateClaims(AuthUser user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.Email),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim("firstName", user.FirstName ?? ""),
            new Claim("lastName", user.LastName ?? ""),
        };

        foreach (var role in user.Roles ?? Array.Empty<string>())
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        return claims;
    }
}

public class LoginModel
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool RememberMe { get; set; }
}

public class AuthUser
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string[] Roles { get; set; } = Array.Empty<string>();
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public AuthUser User { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
}

public class LoginResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
}