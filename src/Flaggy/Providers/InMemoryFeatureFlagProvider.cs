using System.Collections.Concurrent;
using System.Text.Json;
using Flaggy.Abstractions;
using Flaggy.Models;

namespace Flaggy.Providers;

public class InMemoryFeatureFlagProvider : IFeatureFlagProvider
{
    private readonly ConcurrentDictionary<string, FeatureFlag> _flags = new();
    private readonly string _filePath;
    private readonly SemaphoreSlim _fileLock = new(1, 1);

    public InMemoryFeatureFlagProvider(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(Directory.GetCurrentDirectory(), "flaggy-flags.json");
        LoadFromFile();
    }

    public Task<FeatureFlag?> GetFlagAsync(string key, CancellationToken cancellationToken = default)
    {
        _flags.TryGetValue(key, out var flag);
        return Task.FromResult(flag);
    }

    public Task<IEnumerable<FeatureFlag>> GetAllFlagsAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IEnumerable<FeatureFlag>>(_flags.Values.ToList());
    }

    public async Task<bool> CreateFlagAsync(FeatureFlag flag, CancellationToken cancellationToken = default)
    {
        flag.CreatedAt = DateTime.UtcNow;
        flag.UpdatedAt = DateTime.UtcNow;
        var result = _flags.TryAdd(flag.Key, flag);
        if (result)
        {
            await SaveToFileAsync(cancellationToken);
        }
        return result;
    }

    public async Task<bool> UpdateFlagAsync(FeatureFlag flag, CancellationToken cancellationToken = default)
    {
        if (!_flags.ContainsKey(flag.Key))
        {
            return false;
        }

        flag.UpdatedAt = DateTime.UtcNow;
        _flags[flag.Key] = flag;
        await SaveToFileAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteFlagAsync(string key, CancellationToken cancellationToken = default)
    {
        var result = _flags.TryRemove(key, out _);
        if (result)
        {
            await SaveToFileAsync(cancellationToken);
        }
        return result;
    }

    private void LoadFromFile()
    {
        if (!File.Exists(_filePath))
        {
            return;
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            var flags = JsonSerializer.Deserialize<List<FeatureFlag>>(json);
            if (flags != null)
            {
                foreach (var flag in flags)
                {
                    _flags[flag.Key] = flag;
                }
            }
        }
        catch
        {
            // If file is corrupted, start fresh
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

            var flags = _flags.Values.ToList();
            var json = JsonSerializer.Serialize(flags, new JsonSerializerOptions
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
}
