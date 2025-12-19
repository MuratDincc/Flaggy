using System.Collections.Concurrent;
using System.Text.Json;
using Flaggy.Abstractions;
using Flaggy.Models;
using Flaggy.Services;

namespace Flaggy.Providers;

public class InMemoryUserProvider : IUserProvider
{
    private readonly ConcurrentDictionary<string, User> _users = new();
    private readonly string _filePath;
    private readonly SemaphoreSlim _fileLock = new(1, 1);

    public InMemoryUserProvider(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(Directory.GetCurrentDirectory(), "flaggy-users.json");
        LoadFromFile();
        EnsureDefaultUserExists();
    }

    private void LoadFromFile()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                var json = File.ReadAllText(_filePath);
                var users = JsonSerializer.Deserialize<List<User>>(json);
                if (users != null)
                {
                    foreach (var user in users)
                    {
                        _users.TryAdd(user.Username, user);
                    }
                }
            }
        }
        catch
        {
            // If file is corrupted, start fresh
        }
    }

    private void EnsureDefaultUserExists()
    {
        if (_users.IsEmpty)
        {
            var defaultUser = new User
            {
                Username = "admin",
                PasswordHash = PasswordHasher.HashPassword("admin"),
                Email = null,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _users.TryAdd("admin", defaultUser);

            // Save synchronously to ensure default user is persisted
            SaveToFileAsync(default).GetAwaiter().GetResult();
        }
    }

    private async Task SaveToFileAsync(CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var users = _users.Values.ToList();
            var json = JsonSerializer.Serialize(users, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            await File.WriteAllTextAsync(_filePath, json, cancellationToken);
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public Task<User?> GetUserAsync(string username, CancellationToken cancellationToken = default)
    {
        _users.TryGetValue(username, out var user);
        return Task.FromResult(user);
    }

    public Task<IEnumerable<User>> GetAllUsersAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IEnumerable<User>>(_users.Values.ToList());
    }

    public async Task<bool> CreateUserAsync(User user, CancellationToken cancellationToken = default)
    {
        if (user == null)
            return false;

        user.CreatedAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;

        var added = _users.TryAdd(user.Username, user);
        if (added)
        {
            await SaveToFileAsync(cancellationToken);
        }
        return added;
    }

    public async Task<bool> UpdateUserAsync(User user, CancellationToken cancellationToken = default)
    {
        if (user == null)
            return false;

        if (!_users.ContainsKey(user.Username))
            return false;

        user.UpdatedAt = DateTime.UtcNow;
        _users[user.Username] = user;
        await SaveToFileAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteUserAsync(string username, CancellationToken cancellationToken = default)
    {
        var removed = _users.TryRemove(username, out _);
        if (removed)
        {
            await SaveToFileAsync(cancellationToken);
        }
        return removed;
    }

    public Task<bool> UserExistsAsync(string username, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_users.ContainsKey(username));
    }
}
