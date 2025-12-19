using System.Text;
using System.Text.Json;
using Flaggy.Abstractions;
using Flaggy.Models;
using Flaggy.Services;
using Microsoft.AspNetCore.Http;

namespace Flaggy.UI;

public class FlaggyUIMiddleware
{
    private readonly RequestDelegate _next;
    private readonly FlaggyUIOptions _options;
    private const string AuthCookieName = "FlaggyAuth";

    public FlaggyUIMiddleware(RequestDelegate next, FlaggyUIOptions options)
    {
        _next = next;
        _options = options;
    }

    public async Task InvokeAsync(HttpContext context, IFeatureFlagService flagService, IUserProvider userProvider)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        if (!path.StartsWith(_options.RoutePrefix, StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        var relativePath = path.Substring(_options.RoutePrefix.Length).TrimStart('/');

        // Handle login endpoint
        if (relativePath == "api/auth/login" && context.Request.Method == "POST")
        {
            await HandleLogin(context, userProvider);
            return;
        }

        // Handle logout endpoint
        if (relativePath == "api/auth/logout" && context.Request.Method == "POST")
        {
            await HandleLogout(context);
            return;
        }

        // Check authentication
        if (_options.EnableAuthentication)
        {
            if (!await IsAuthenticatedAsync(context, userProvider))
            {
                // Serve login page if not authenticated
                await ServeLoginHtml(context);
                return;
            }
        }

        // Check existing authorization filters
        if (_options.RequireAuthorization || _options.AuthorizationFilter != null)
        {
            if (_options.AuthorizationFilter != null && !_options.AuthorizationFilter(context))
            {
                context.Response.StatusCode = 403;
                return;
            }
        }

        if (string.IsNullOrEmpty(relativePath) || relativePath == "index.html")
        {
            await ServeIndexHtml(context);
            return;
        }

        if (relativePath == "users" || relativePath == "users.html")
        {
            await ServeUserManagementHtml(context);
            return;
        }

        if (relativePath.StartsWith("api/users", StringComparison.OrdinalIgnoreCase))
        {
            await HandleUserApiRequest(context, userProvider, relativePath);
            return;
        }

        if (relativePath.StartsWith("api/flags", StringComparison.OrdinalIgnoreCase))
        {
            await HandleApiRequest(context, flagService, relativePath);
            return;
        }

        if (relativePath == "api/cache/clear" && context.Request.Method == "POST")
        {
            await HandleCacheClear(context, flagService);
            return;
        }

        context.Response.StatusCode = 404;
    }

    private async Task<bool> IsAuthenticatedAsync(HttpContext context, IUserProvider userProvider)
    {
        if (!_options.EnableAuthentication)
            return true;

        if (!context.Request.Cookies.TryGetValue(AuthCookieName, out var cookieValue))
            return false;

        try
        {
            // Decode the token to extract username
            var decodedToken = Encoding.UTF8.GetString(Convert.FromBase64String(cookieValue));
            var parts = decodedToken.Split(':');
            if (parts.Length < 2 || parts[0] != "FlaggyAuth")
                return false;

            var username = parts[1];

            // Verify user still exists in database
            var user = await userProvider.GetUserAsync(username, context.RequestAborted);
            return user != null;
        }
        catch
        {
            return false;
        }
    }

    private string GenerateAuthToken(string username)
    {
        // Token format: Base64("FlaggyAuth:username:timestamp")
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return Convert.ToBase64String(Encoding.UTF8.GetBytes($"FlaggyAuth:{username}:{timestamp}"));
    }

    private async Task HandleLogin(HttpContext context, IUserProvider userProvider)
    {
        try
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var loginRequest = await JsonSerializer.DeserializeAsync<LoginRequest>(context.Request.Body, options);

            if (loginRequest == null || string.IsNullOrWhiteSpace(loginRequest.Username) || string.IsNullOrWhiteSpace(loginRequest.Password))
            {
                context.Response.StatusCode = 400;
                return;
            }

            bool authenticated = false;
            string username = loginRequest.Username;

            // Authenticate using database only
            var user = await userProvider.GetUserAsync(loginRequest.Username, context.RequestAborted);
            if (user != null && PasswordHasher.VerifyPassword(loginRequest.Password, user.PasswordHash))
            {
                authenticated = true;
            }

            if (authenticated)
            {
                // Set authentication cookie
                context.Response.Cookies.Append(AuthCookieName, GenerateAuthToken(username), new CookieOptions
                {
                    HttpOnly = true,
                    SameSite = SameSiteMode.Strict,
                    Expires = DateTimeOffset.UtcNow.AddHours(24)
                });

                context.Response.ContentType = "application/json";
                await JsonSerializer.SerializeAsync(context.Response.Body, new { success = true });
            }
            else
            {
                context.Response.StatusCode = 401;
                context.Response.ContentType = "application/json";
                await JsonSerializer.SerializeAsync(context.Response.Body, new { error = "Invalid username or password" });
            }
        }
        catch
        {
            context.Response.StatusCode = 400;
        }
    }

    private async Task HandleLogout(HttpContext context)
    {
        context.Response.Cookies.Delete(AuthCookieName);
        context.Response.ContentType = "application/json";
        await JsonSerializer.SerializeAsync(context.Response.Body, new { success = true });
    }

    private async Task HandleCacheClear(HttpContext context, IFeatureFlagService flagService)
    {
        try
        {
            await flagService.RefreshCacheAsync(context.RequestAborted);
            context.Response.ContentType = "application/json";
            await JsonSerializer.SerializeAsync(context.Response.Body, new { success = true, message = "Cache cleared successfully" });
        }
        catch (Exception ex)
        {
            context.Response.StatusCode = 500;
            context.Response.ContentType = "application/json";
            await JsonSerializer.SerializeAsync(context.Response.Body, new { success = false, error = ex.Message });
        }
    }

    private class LoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    private async Task HandleApiRequest(HttpContext context, IFeatureFlagService flagService, string path)
    {
        try
        {
            if (path == "api/flags" && context.Request.Method == "GET")
            {
                var flags = await flagService.GetAllFlagsAsync(context.RequestAborted);
                await WriteJsonResponse(context, flags);
            }
            else if (path.StartsWith("api/flags/") && context.Request.Method == "GET")
            {
                var key = path.Substring("api/flags/".Length);
                var flag = await flagService.GetFlagAsync(key, context.RequestAborted);
                if (flag == null)
                {
                    context.Response.StatusCode = 404;
                    return;
                }
                await WriteJsonResponse(context, flag);
            }
            else if (path == "api/flags" && context.Request.Method == "POST")
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                var flag = await JsonSerializer.DeserializeAsync<FeatureFlag>(context.Request.Body, options);
                if (flag == null)
                {
                    context.Response.StatusCode = 400;
                    return;
                }

                // Check if flag with same key already exists
                var existingFlag = await flagService.GetFlagAsync(flag.Key, context.RequestAborted);
                if (existingFlag != null)
                {
                    context.Response.StatusCode = 409; // Conflict
                    context.Response.ContentType = "application/json";
                    await JsonSerializer.SerializeAsync(context.Response.Body, new { error = $"A flag with key '{flag.Key}' already exists." });
                    return;
                }

                var result = await flagService.CreateFlagAsync(flag, context.RequestAborted);
                await WriteJsonResponse(context, new { success = result });
            }
            else if (path.StartsWith("api/flags/") && context.Request.Method == "PUT")
            {
                var key = path.Substring("api/flags/".Length);
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                var flag = await JsonSerializer.DeserializeAsync<FeatureFlag>(context.Request.Body, options);
                if (flag == null)
                {
                    context.Response.StatusCode = 400;
                    return;
                }
                flag.Key = key;
                var result = await flagService.UpdateFlagAsync(flag, context.RequestAborted);
                await WriteJsonResponse(context, new { success = result });
            }
            else if (path.StartsWith("api/flags/") && context.Request.Method == "DELETE")
            {
                var key = path.Substring("api/flags/".Length);
                var result = await flagService.DeleteFlagAsync(key, context.RequestAborted);
                await WriteJsonResponse(context, new { success = result });
            }
            else
            {
                context.Response.StatusCode = 404;
            }
        }
        catch (Exception ex)
        {
            context.Response.StatusCode = 500;
            context.Response.ContentType = "application/json";
            var error = new { error = ex.Message, type = ex.GetType().Name };
            await JsonSerializer.SerializeAsync(context.Response.Body, error);
        }
    }

    private async Task HandleUserApiRequest(HttpContext context, IUserProvider userProvider, string path)
    {
        try
        {
            if (path == "api/users" && context.Request.Method == "GET")
            {
                var users = await userProvider.GetAllUsersAsync(context.RequestAborted);
                // Never send password hashes to the client
                var userDtos = users.Select(u => new
                {
                    username = u.Username,
                    email = u.Email,
                    createdAt = u.CreatedAt,
                    updatedAt = u.UpdatedAt
                });
                await WriteJsonResponse(context, userDtos);
            }
            else if (path.StartsWith("api/users/") && context.Request.Method == "GET")
            {
                var username = path.Substring("api/users/".Length);
                var user = await userProvider.GetUserAsync(username, context.RequestAborted);
                if (user == null)
                {
                    context.Response.StatusCode = 404;
                    return;
                }
                // Never send password hash to the client
                var userDto = new
                {
                    username = user.Username,
                    email = user.Email,
                    createdAt = user.CreatedAt,
                    updatedAt = user.UpdatedAt
                };
                await WriteJsonResponse(context, userDto);
            }
            else if (path == "api/users" && context.Request.Method == "POST")
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var createRequest = await JsonSerializer.DeserializeAsync<CreateUserRequest>(context.Request.Body, options);

                if (createRequest == null || string.IsNullOrWhiteSpace(createRequest.Username) || string.IsNullOrWhiteSpace(createRequest.Password))
                {
                    context.Response.StatusCode = 400;
                    context.Response.ContentType = "application/json";
                    await JsonSerializer.SerializeAsync(context.Response.Body, new { error = "Username and password are required" });
                    return;
                }

                // Check if user already exists
                var exists = await userProvider.UserExistsAsync(createRequest.Username, context.RequestAborted);
                if (exists)
                {
                    context.Response.StatusCode = 409;
                    context.Response.ContentType = "application/json";
                    await JsonSerializer.SerializeAsync(context.Response.Body, new { error = $"User '{createRequest.Username}' already exists" });
                    return;
                }

                var user = new User
                {
                    Username = createRequest.Username,
                    PasswordHash = PasswordHasher.HashPassword(createRequest.Password),
                    Email = createRequest.Email,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                var result = await userProvider.CreateUserAsync(user, context.RequestAborted);
                await WriteJsonResponse(context, new { success = result });
            }
            else if (path.StartsWith("api/users/") && context.Request.Method == "PUT")
            {
                var username = path.Substring("api/users/".Length);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var updateRequest = await JsonSerializer.DeserializeAsync<UpdateUserRequest>(context.Request.Body, options);

                if (updateRequest == null)
                {
                    context.Response.StatusCode = 400;
                    return;
                }

                var user = await userProvider.GetUserAsync(username, context.RequestAborted);
                if (user == null)
                {
                    context.Response.StatusCode = 404;
                    return;
                }

                // Update email if provided
                if (!string.IsNullOrWhiteSpace(updateRequest.Email))
                {
                    user.Email = updateRequest.Email;
                }

                // Update password if provided
                if (!string.IsNullOrWhiteSpace(updateRequest.Password))
                {
                    user.PasswordHash = PasswordHasher.HashPassword(updateRequest.Password);
                }

                user.UpdatedAt = DateTime.UtcNow;

                var result = await userProvider.UpdateUserAsync(user, context.RequestAborted);
                await WriteJsonResponse(context, new { success = result });
            }
            else if (path.StartsWith("api/users/") && context.Request.Method == "DELETE")
            {
                var username = path.Substring("api/users/".Length);

                // Prevent deleting the admin user
                if (username.Equals("admin", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.StatusCode = 400;
                    context.Response.ContentType = "application/json";
                    await JsonSerializer.SerializeAsync(context.Response.Body, new { error = "Cannot delete the admin user" });
                    return;
                }

                // Prevent deleting the last user (admin lockout protection)
                var allUsers = await userProvider.GetAllUsersAsync(context.RequestAborted);
                if (allUsers.Count() <= 1)
                {
                    context.Response.StatusCode = 400;
                    context.Response.ContentType = "application/json";
                    await JsonSerializer.SerializeAsync(context.Response.Body, new { error = "Cannot delete the last user" });
                    return;
                }

                var result = await userProvider.DeleteUserAsync(username, context.RequestAborted);
                await WriteJsonResponse(context, new { success = result });
            }
            else
            {
                context.Response.StatusCode = 404;
            }
        }
        catch (Exception ex)
        {
            context.Response.StatusCode = 500;
            context.Response.ContentType = "application/json";
            var error = new { error = ex.Message, type = ex.GetType().Name };
            await JsonSerializer.SerializeAsync(context.Response.Body, error);
        }
    }

    private class CreateUserRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string? Email { get; set; }
    }

    private class UpdateUserRequest
    {
        public string? Email { get; set; }
        public string? Password { get; set; }
    }

    private async Task WriteJsonResponse(HttpContext context, object data)
    {
        context.Response.ContentType = "application/json";
        await JsonSerializer.SerializeAsync(context.Response.Body, data, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
    }

    private async Task ServeIndexHtml(HttpContext context)
    {
        context.Response.ContentType = "text/html";
        var html = GetIndexHtml(_options.RoutePrefix);
        await context.Response.WriteAsync(html, Encoding.UTF8);
    }

    private async Task ServeLoginHtml(HttpContext context)
    {
        context.Response.ContentType = "text/html";
        var html = GetLoginHtml(_options.RoutePrefix);
        await context.Response.WriteAsync(html, Encoding.UTF8);
    }

    private async Task ServeUserManagementHtml(HttpContext context)
    {
        context.Response.ContentType = "text/html";
        var html = GetUserManagementHtml(_options.RoutePrefix);
        await context.Response.WriteAsync(html, Encoding.UTF8);
    }

    private string GetLoginHtml(string basePath)
    {
        return @"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Flaggy Login</title>
    <style>
        * { margin: 0; padding: 0; box-sizing: border-box; }
        body {
            font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            display: flex;
            justify-content: center;
            align-items: center;
            min-height: 100vh;
        }
        .login-container {
            background: white;
            padding: 40px;
            border-radius: 12px;
            box-shadow: 0 10px 40px rgba(0,0,0,0.2);
            width: 100%;
            max-width: 400px;
        }
        .logo {
            text-align: center;
            margin-bottom: 30px;
        }
        .logo h1 {
            color: #2563eb;
            font-size: 32px;
            margin-bottom: 5px;
        }
        .logo p {
            color: #6b7280;
            font-size: 14px;
        }
        .form-group {
            margin-bottom: 20px;
        }
        .form-group label {
            display: block;
            margin-bottom: 8px;
            font-weight: 500;
            color: #374151;
        }
        .form-group input {
            width: 100%;
            padding: 12px;
            border: 1px solid #d1d5db;
            border-radius: 6px;
            font-size: 14px;
            transition: border-color 0.3s;
        }
        .form-group input:focus {
            outline: none;
            border-color: #2563eb;
        }
        .btn-login {
            width: 100%;
            padding: 12px;
            background: #2563eb;
            color: white;
            border: none;
            border-radius: 6px;
            font-size: 16px;
            font-weight: 600;
            cursor: pointer;
            transition: background 0.3s;
        }
        .btn-login:hover {
            background: #1d4ed8;
        }
        .btn-login:disabled {
            background: #9ca3af;
            cursor: not-allowed;
        }
        .error-message {
            display: none;
            background: #fee2e2;
            color: #dc2626;
            padding: 12px;
            border-radius: 6px;
            margin-bottom: 20px;
            font-size: 14px;
        }
        .error-message.show {
            display: block;
        }
    </style>
</head>
<body>
    <div class=""login-container"">
        <div class=""logo"">
            <h1>Flaggy</h1>
            <p>Dashboard Login</p>
        </div>

        <div id=""errorMessage"" class=""error-message""></div>

        <form id=""loginForm"" onsubmit=""return false;"">
            <div class=""form-group"">
                <label for=""username"">Username</label>
                <input type=""text"" id=""username"" required autofocus>
            </div>

            <div class=""form-group"">
                <label for=""password"">Password</label>
                <input type=""password"" id=""password"" required>
            </div>

            <button type=""submit"" class=""btn-login"" onclick=""login()"">Login</button>
        </form>
    </div>

    <script>
        const basePath = '" + basePath + @"';

        function showError(message) {
            const errorElement = document.getElementById('errorMessage');
            errorElement.textContent = message;
            errorElement.classList.add('show');
        }

        function hideError() {
            const errorElement = document.getElementById('errorMessage');
            errorElement.textContent = '';
            errorElement.classList.remove('show');
        }

        async function login() {
            const username = document.getElementById('username').value;
            const password = document.getElementById('password').value;

            if (!username || !password) {
                showError('Please enter both username and password');
                return;
            }

            hideError();

            try {
                const response = await fetch(`${basePath}/api/auth/login`, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ username, password })
                });

                if (response.ok) {
                    window.location.reload();
                } else {
                    const error = await response.json();
                    showError(error.error || 'Login failed');
                }
            } catch (error) {
                showError('An error occurred. Please try again.');
            }
        }

        document.getElementById('loginForm').addEventListener('submit', (e) => {
            e.preventDefault();
            login();
        });

        document.addEventListener('keypress', (e) => {
            if (e.key === 'Enter') {
                login();
            }
        });
    </script>
</body>
</html>";
    }

    private string GetIndexHtml(string basePath)
    {
        return @"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Flaggy Dashboard</title>
    <style>
        * { margin: 0; padding: 0; box-sizing: border-box; }
        body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; background: #f5f5f5; }
        .container { max-width: 1200px; margin: 0 auto; padding: 20px; }
        .header { background: #2563eb; color: white; padding: 20px; margin-bottom: 30px; border-radius: 8px; display: flex; justify-content: space-between; align-items: center; }
        .header-content h1 { font-size: 32px; margin-bottom: 5px; }
        .header-content p { opacity: 0.9; }
        .header-actions { display: flex; gap: 10px; }
        .btn-logout { background: rgba(255,255,255,0.2); color: white; padding: 8px 16px; border: 1px solid rgba(255,255,255,0.3); border-radius: 6px; cursor: pointer; font-size: 14px; }
        .btn-logout:hover { background: rgba(255,255,255,0.3); }
        .btn-cache { background: rgba(255,255,255,0.2); color: white; padding: 8px 16px; border: 1px solid rgba(255,255,255,0.3); border-radius: 6px; cursor: pointer; font-size: 14px; }
        .btn-cache:hover { background: rgba(255,255,255,0.3); }
        .tabs { display: flex; gap: 5px; margin-bottom: 20px; border-bottom: 2px solid #e5e7eb; }
        .tab { padding: 12px 24px; background: transparent; border: none; cursor: pointer; font-size: 14px; font-weight: 500; color: #6b7280; border-bottom: 2px solid transparent; margin-bottom: -2px; }
        .tab:hover { color: #2563eb; }
        .tab.active { color: #2563eb; border-bottom-color: #2563eb; }
        .actions { margin-bottom: 20px; display: flex; gap: 10px; }
        .btn { padding: 10px 20px; border: none; border-radius: 6px; cursor: pointer; font-size: 14px; font-weight: 500; }
        .btn-primary { background: #2563eb; color: white; }
        .btn-primary:hover { background: #1d4ed8; }
        .btn-secondary { background: #6b7280; color: white; }
        .btn-secondary:hover { background: #4b5563; }
        .btn-danger { background: #dc2626; color: white; }
        .btn-danger:hover { background: #b91c1c; }
        .btn-success { background: #16a34a; color: white; }
        .btn-success:hover { background: #15803d; }
        .flags-grid { display: grid; gap: 15px; }
        .flag-card { background: white; padding: 20px; border-radius: 8px; box-shadow: 0 1px 3px rgba(0,0,0,0.1); display: flex; justify-content: space-between; align-items: center; }
        .flag-info h3 { font-size: 18px; margin-bottom: 5px; }
        .flag-info p { color: #6b7280; font-size: 14px; }
        .flag-status { display: flex; align-items: center; gap: 15px; }
        .status-badge { padding: 6px 12px; border-radius: 4px; font-size: 12px; font-weight: 600; }
        .status-enabled { background: #dcfce7; color: #16a34a; }
        .status-disabled { background: #fee2e2; color: #dc2626; }
        .modal { display: none; position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0,0,0,0.5); justify-content: center; align-items: center; }
        .modal.active { display: flex; }
        .modal-content { background: white; padding: 30px; border-radius: 8px; max-width: 500px; width: 90%; }
        .modal-content h2 { margin-bottom: 20px; }
        .form-group { margin-bottom: 15px; }
        .form-group label { display: block; margin-bottom: 5px; font-weight: 500; }
        .form-group input, .form-group textarea { width: 100%; padding: 10px; border: 1px solid #d1d5db; border-radius: 6px; font-size: 14px; }
        .form-group textarea { resize: vertical; min-height: 80px; }
        .checkbox-group { display: flex; align-items: center; gap: 10px; }
        .checkbox-group input[type=""checkbox""] { width: auto; }
        .modal-actions { display: flex; gap: 10px; margin-top: 20px; }
        .empty-state { text-align: center; padding: 60px 20px; color: #6b7280; }
        .error-message { display: none; background: #fee2e2; color: #dc2626; padding: 12px; border-radius: 6px; margin-bottom: 15px; font-size: 14px; }
        .error-message.show { display: block; }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <div class=""header-content"">
                <h1>Flaggy Dashboard</h1>
                <p>Manage your feature flags</p>
            </div>
            <div class=""header-actions"">
                <button class=""btn-cache"" onclick=""clearCache()"">Clear Cache</button>
                <button class=""btn-logout"" onclick=""logout()"">Logout</button>
            </div>
        </div>

        <div class=""tabs"">
            <button class=""tab active"" onclick=""window.location.href='" + basePath + @"'"">Feature Flags</button>
            <button class=""tab"" onclick=""window.location.href='" + basePath + @"/users'"">Users</button>
        </div>

        <div class=""actions"">
            <button class=""btn btn-primary"" onclick=""openCreateModal()"">Create Flag</button>
            <button class=""btn btn-secondary"" onclick=""loadFlags()"">Refresh</button>
        </div>

        <div id=""flagsContainer"" class=""flags-grid""></div>
    </div>

    <div id=""modal"" class=""modal"">
        <div class=""modal-content"">
            <h2 id=""modalTitle"">Create Flag</h2>
            <div id=""errorMessage"" class=""error-message""></div>
            <form id=""flagForm"" onsubmit=""return false;"">
                <div class=""form-group"">
                    <label>Key</label>
                    <input type=""text"" id=""flagKey"" required>
                </div>
                <div class=""form-group checkbox-group"">
                    <input type=""checkbox"" id=""flagEnabled"">
                    <label>Enabled (Publish this flag)</label>
                </div>
                <div class=""form-group"">
                    <label>Value (optional)</label>
                    <input type=""text"" id=""flagValue"" placeholder=""e.g., 100, 0.15, or any string value"">
                </div>
                <div class=""form-group"">
                    <label>Description</label>
                    <textarea id=""flagDescription""></textarea>
                </div>
                <div class=""modal-actions"">
                    <button type=""button"" class=""btn btn-success"" onclick=""saveFlag()"">Save</button>
                    <button type=""button"" class=""btn btn-secondary"" onclick=""closeModal()"">Cancel</button>
                </div>
            </form>
        </div>
    </div>

    <script>
        const basePath = '" + basePath + @"';
        let flags = [];
        let editingKey = null;

        async function loadFlags() {
            try {
                const response = await fetch(`${basePath}/api/flags`);
                flags = await response.json();
                renderFlags();
            } catch (error) {
                console.error('Error loading flags:', error);
            }
        }

        function renderFlags() {
            const container = document.getElementById('flagsContainer');
            if (flags.length === 0) {
                container.innerHTML = '<div class=""empty-state"">No feature flags yet. Create your first flag!</div>';
                return;
            }

            container.innerHTML = flags.map(flag => `
                <div class=""flag-card"">
                    <div class=""flag-info"">
                        <h3>${flag.key}</h3>
                        <p>${flag.description || 'No description'}</p>
                    </div>
                    <div class=""flag-status"">
                        <span class=""status-badge ${flag.isEnabled ? 'status-enabled' : 'status-disabled'}"">
                            ${flag.isEnabled ? 'Enabled' : 'Disabled'}
                        </span>
                        <button class=""btn btn-primary"" onclick=""editFlag('${flag.key}')"">Edit</button>
                        <button class=""btn btn-danger"" onclick=""deleteFlag('${flag.key}')"">Delete</button>
                    </div>
                </div>
            `).join('');
        }

        function openCreateModal() {
            editingKey = null;
            document.getElementById('modalTitle').textContent = 'Create Flag';
            document.getElementById('flagKey').value = '';
            document.getElementById('flagKey').disabled = false;
            document.getElementById('flagEnabled').checked = false;
            document.getElementById('flagValue').value = '';
            document.getElementById('flagDescription').value = '';
            hideError();
            document.getElementById('modal').classList.add('active');
        }

        function editFlag(key) {
            editingKey = key;
            const flag = flags.find(f => f.key === key);
            if (!flag) return;

            document.getElementById('modalTitle').textContent = 'Edit Flag';
            document.getElementById('flagKey').value = flag.key;
            document.getElementById('flagKey').disabled = true;
            document.getElementById('flagEnabled').checked = flag.isEnabled;
            document.getElementById('flagValue').value = flag.value || '';
            document.getElementById('flagDescription').value = flag.description || '';
            hideError();
            document.getElementById('modal').classList.add('active');
        }

        function closeModal() {
            document.getElementById('modal').classList.remove('active');
        }

        function showError(message) {
            const errorElement = document.getElementById('errorMessage');
            errorElement.textContent = message;
            errorElement.classList.add('show');
        }

        function hideError() {
            const errorElement = document.getElementById('errorMessage');
            errorElement.textContent = '';
            errorElement.classList.remove('show');
        }

        async function saveFlag() {
            const key = document.getElementById('flagKey').value;
            const isEnabled = document.getElementById('flagEnabled').checked;
            const value = document.getElementById('flagValue').value || null;
            const description = document.getElementById('flagDescription').value;

            const flag = { key, isEnabled, value, description };

            try {
                hideError();
                let response;
                if (editingKey) {
                    response = await fetch(`${basePath}/api/flags/${editingKey}`, {
                        method: 'PUT',
                        headers: { 'Content-Type': 'application/json' },
                        body: JSON.stringify(flag)
                    });
                } else {
                    response = await fetch(`${basePath}/api/flags`, {
                        method: 'POST',
                        headers: { 'Content-Type': 'application/json' },
                        body: JSON.stringify(flag)
                    });
                }

                if (response.ok) {
                    closeModal();
                    await loadFlags();
                } else {
                    const errorData = await response.json();
                    showError(errorData.error || 'An error occurred while saving the flag.');
                }
            } catch (error) {
                console.error('Error saving flag:', error);
                showError('Failed to save flag. Please try again.');
            }
        }

        async function deleteFlag(key) {
            if (!confirm(`Are you sure you want to delete flag '${key}'?`)) return;

            try {
                const response = await fetch(`${basePath}/api/flags/${key}`, { method: 'DELETE' });
                if (response.ok) {
                    await loadFlags();
                }
            } catch (error) {
                console.error('Error deleting flag:', error);
            }
        }

        async function clearCache() {
            if (!confirm('Are you sure you want to clear the cache? This will refresh all feature flags from the database.')) {
                return;
            }

            try {
                const response = await fetch(`${basePath}/api/cache/clear`, { method: 'POST' });
                if (response.ok) {
                    const data = await response.json();
                    alert(data.message || 'Cache cleared successfully');
                    await loadFlags();
                } else {
                    alert('Failed to clear cache');
                }
            } catch (error) {
                console.error('Error clearing cache:', error);
                alert('Failed to clear cache');
            }
        }

        async function logout() {
            try {
                const response = await fetch(`${basePath}/api/auth/logout`, { method: 'POST' });
                if (response.ok) {
                    window.location.reload();
                }
            } catch (error) {
                console.error('Error logging out:', error);
            }
        }

        loadFlags();
    </script>
</body>
</html>";
    }

    private string GetUserManagementHtml(string basePath)
    {
        return @"<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Flaggy - User Management</title>
    <style>
        * { margin: 0; padding: 0; box-sizing: border-box; }
        body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; background: #f5f5f5; }
        .container { max-width: 1200px; margin: 0 auto; padding: 20px; }
        .header { background: #2563eb; color: white; padding: 20px; margin-bottom: 30px; border-radius: 8px; display: flex; justify-content: space-between; align-items: center; }
        .header-content h1 { font-size: 32px; margin-bottom: 5px; }
        .header-content p { opacity: 0.9; }
        .header-actions { display: flex; gap: 10px; }
        .btn-logout { background: rgba(255,255,255,0.2); color: white; padding: 8px 16px; border: 1px solid rgba(255,255,255,0.3); border-radius: 6px; cursor: pointer; font-size: 14px; }
        .btn-logout:hover { background: rgba(255,255,255,0.3); }
        .btn-cache { background: rgba(255,255,255,0.2); color: white; padding: 8px 16px; border: 1px solid rgba(255,255,255,0.3); border-radius: 6px; cursor: pointer; font-size: 14px; }
        .btn-cache:hover { background: rgba(255,255,255,0.3); }
        .tabs { display: flex; gap: 5px; margin-bottom: 20px; border-bottom: 2px solid #e5e7eb; }
        .tab { padding: 12px 24px; background: transparent; border: none; cursor: pointer; font-size: 14px; font-weight: 500; color: #6b7280; border-bottom: 2px solid transparent; margin-bottom: -2px; }
        .tab:hover { color: #2563eb; }
        .tab.active { color: #2563eb; border-bottom-color: #2563eb; }
        .actions { margin-bottom: 20px; display: flex; gap: 10px; }
        .btn { padding: 10px 20px; border: none; border-radius: 6px; cursor: pointer; font-size: 14px; font-weight: 500; }
        .btn-primary { background: #2563eb; color: white; }
        .btn-primary:hover { background: #1d4ed8; }
        .btn-secondary { background: #6b7280; color: white; }
        .btn-secondary:hover { background: #4b5563; }
        .btn-danger { background: #dc2626; color: white; }
        .btn-danger:hover { background: #b91c1c; }
        .btn-success { background: #16a34a; color: white; }
        .btn-success:hover { background: #15803d; }
        .users-grid { display: grid; gap: 15px; }
        .user-card { background: white; padding: 20px; border-radius: 8px; box-shadow: 0 1px 3px rgba(0,0,0,0.1); display: flex; justify-content: space-between; align-items: center; }
        .user-info h3 { font-size: 18px; margin-bottom: 5px; }
        .user-info p { color: #6b7280; font-size: 14px; }
        .user-actions { display: flex; align-items: center; gap: 10px; }
        .modal { display: none; position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0,0,0,0.5); justify-content: center; align-items: center; }
        .modal.active { display: flex; }
        .modal-content { background: white; padding: 30px; border-radius: 8px; max-width: 500px; width: 90%; }
        .modal-content h2 { margin-bottom: 20px; }
        .form-group { margin-bottom: 15px; }
        .form-group label { display: block; margin-bottom: 5px; font-weight: 500; }
        .form-group input { width: 100%; padding: 10px; border: 1px solid #d1d5db; border-radius: 6px; font-size: 14px; }
        .form-help { font-size: 12px; color: #6b7280; margin-top: 5px; }
        .modal-actions { display: flex; gap: 10px; margin-top: 20px; }
        .empty-state { text-align: center; padding: 60px 20px; color: #6b7280; }
        .error-message { display: none; background: #fee2e2; color: #dc2626; padding: 12px; border-radius: 6px; margin-bottom: 15px; font-size: 14px; }
        .error-message.show { display: block; }
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <div class=""header-content"">
                <h1>Flaggy Dashboard</h1>
                <p>User Management</p>
            </div>
            <div class=""header-actions"">
                <button class=""btn-cache"" onclick=""clearCache()"">Clear Cache</button>
                <button class=""btn-logout"" onclick=""logout()"">Logout</button>
            </div>
        </div>

        <div class=""tabs"">
            <button class=""tab"" onclick=""window.location.href='" + basePath + @"'"">Feature Flags</button>
            <button class=""tab active"" onclick=""window.location.href='" + basePath + @"/users'"">Users</button>
        </div>

        <div class=""actions"">
            <button class=""btn btn-primary"" onclick=""openCreateModal()"">Create User</button>
            <button class=""btn btn-secondary"" onclick=""loadUsers()"">Refresh</button>
        </div>

        <div id=""usersContainer"" class=""users-grid""></div>
    </div>

    <div id=""modal"" class=""modal"">
        <div class=""modal-content"">
            <h2 id=""modalTitle"">Create User</h2>
            <div id=""errorMessage"" class=""error-message""></div>
            <form id=""userForm"" onsubmit=""return false;"">
                <div class=""form-group"">
                    <label>Username</label>
                    <input type=""text"" id=""userUsername"" required>
                </div>
                <div class=""form-group"">
                    <label>Email (optional)</label>
                    <input type=""email"" id=""userEmail"">
                </div>
                <div class=""form-group"">
                    <label>Password</label>
                    <input type=""password"" id=""userPassword"" required>
                    <div class=""form-help"" id=""passwordHelp"">Enter a secure password</div>
                </div>
                <div class=""modal-actions"">
                    <button type=""button"" class=""btn btn-success"" onclick=""saveUser()"">Save</button>
                    <button type=""button"" class=""btn btn-secondary"" onclick=""closeModal()"">Cancel</button>
                </div>
            </form>
        </div>
    </div>

    <script>
        const basePath = '" + basePath + @"';
        let users = [];
        let editingUsername = null;

        async function loadUsers() {
            try {
                const response = await fetch(`${basePath}/api/users`);
                users = await response.json();
                renderUsers();
            } catch (error) {
                console.error('Error loading users:', error);
            }
        }

        function renderUsers() {
            const container = document.getElementById('usersContainer');
            if (users.length === 0) {
                container.innerHTML = '<div class=""empty-state"">No users yet. Create your first user!</div>';
                return;
            }

            container.innerHTML = users.map(user => `
                <div class=""user-card"">
                    <div class=""user-info"">
                        <h3>${user.username}${user.username.toLowerCase() === 'admin' ? ' <span style=""color: #2563eb; font-size: 12px;"">(System Admin)</span>' : ''}</h3>
                        <p>${user.email || 'No email'}</p>
                    </div>
                    <div class=""user-actions"">
                        <button class=""btn btn-primary"" onclick=""editUser('${user.username}')"">Edit</button>
                        ${user.username.toLowerCase() !== 'admin' ? '<button class=""btn btn-danger"" onclick=""deleteUser(\'' + user.username + '\')"">Delete</button>' : ''}
                    </div>
                </div>
            `).join('');
        }

        function openCreateModal() {
            editingUsername = null;
            document.getElementById('modalTitle').textContent = 'Create User';
            document.getElementById('userUsername').value = '';
            document.getElementById('userUsername').disabled = false;
            document.getElementById('userEmail').value = '';
            document.getElementById('userPassword').value = '';
            document.getElementById('userPassword').required = true;
            document.getElementById('passwordHelp').textContent = 'Enter a secure password';
            hideError();
            document.getElementById('modal').classList.add('active');
        }

        function editUser(username) {
            editingUsername = username;
            const user = users.find(u => u.username === username);
            if (!user) return;

            document.getElementById('modalTitle').textContent = 'Edit User';
            document.getElementById('userUsername').value = user.username;
            document.getElementById('userUsername').disabled = true;
            document.getElementById('userEmail').value = user.email || '';
            document.getElementById('userPassword').value = '';
            document.getElementById('userPassword').required = false;
            document.getElementById('passwordHelp').textContent = 'Leave blank to keep current password';
            hideError();
            document.getElementById('modal').classList.add('active');
        }

        function closeModal() {
            document.getElementById('modal').classList.remove('active');
        }

        function showError(message) {
            const errorElement = document.getElementById('errorMessage');
            errorElement.textContent = message;
            errorElement.classList.add('show');
        }

        function hideError() {
            const errorElement = document.getElementById('errorMessage');
            errorElement.textContent = '';
            errorElement.classList.remove('show');
        }

        async function saveUser() {
            const username = document.getElementById('userUsername').value;
            const email = document.getElementById('userEmail').value;
            const password = document.getElementById('userPassword').value;

            const userData = {
                username: username,
                email: email || null,
                password: password || null
            };

            try {
                hideError();
                let response;
                if (editingUsername) {
                    response = await fetch(`${basePath}/api/users/${editingUsername}`, {
                        method: 'PUT',
                        headers: { 'Content-Type': 'application/json' },
                        body: JSON.stringify(userData)
                    });
                } else {
                    if (!password) {
                        showError('Password is required for new users');
                        return;
                    }
                    response = await fetch(`${basePath}/api/users`, {
                        method: 'POST',
                        headers: { 'Content-Type': 'application/json' },
                        body: JSON.stringify(userData)
                    });
                }

                if (response.ok) {
                    closeModal();
                    await loadUsers();
                } else {
                    const errorData = await response.json();
                    showError(errorData.error || 'An error occurred while saving the user.');
                }
            } catch (error) {
                console.error('Error saving user:', error);
                showError('Failed to save user. Please try again.');
            }
        }

        async function deleteUser(username) {
            if (!confirm(`Are you sure you want to delete user '${username}'?`)) return;

            try {
                const response = await fetch(`${basePath}/api/users/${username}`, { method: 'DELETE' });
                if (response.ok) {
                    await loadUsers();
                } else {
                    const errorData = await response.json();
                    alert(errorData.error || 'Failed to delete user');
                }
            } catch (error) {
                console.error('Error deleting user:', error);
                alert('Failed to delete user');
            }
        }

        async function clearCache() {
            if (!confirm('Are you sure you want to clear the cache? This will refresh all feature flags from the database.')) {
                return;
            }

            try {
                const response = await fetch(`${basePath}/api/cache/clear`, { method: 'POST' });
                if (response.ok) {
                    const data = await response.json();
                    alert(data.message || 'Cache cleared successfully');
                } else {
                    alert('Failed to clear cache');
                }
            } catch (error) {
                console.error('Error clearing cache:', error);
                alert('Failed to clear cache');
            }
        }

        async function logout() {
            try {
                const response = await fetch(`${basePath}/api/auth/logout`, { method: 'POST' });
                if (response.ok) {
                    window.location.reload();
                }
            } catch (error) {
                console.error('Error logging out:', error);
            }
        }

        loadUsers();
    </script>
</body>
</html>";
    }
}
