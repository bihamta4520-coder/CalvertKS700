using System.IO;
using CalvertKS700.Presentation.Services;
using Serilog;

namespace CalvertKS700.Presentation.Services;

/// <summary>
/// File service implementation
/// </summary>
public sealed class FileService : IFileService
{
    private readonly ILogger _logger;

    public FileService(ILogger logger)
    {
        _logger = logger;
    }

    public async Task<string> ReadTextAsync(string path)
    {
        try
        {
            return await File.ReadAllTextAsync(path);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to read file: {Path}", path);
            throw;
        }
    }

    public async Task WriteTextAsync(string path, string content)
    {
        try
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            await File.WriteAllTextAsync(path, content);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to write file: {Path}", path);
            throw;
        }
    }

    public async Task<byte[]> ReadBytesAsync(string path)
    {
        try
        {
            return await File.ReadAllBytesAsync(path);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to read file bytes: {Path}", path);
            throw;
        }
    }

    public async Task WriteBytesAsync(string path, byte[] content)
    {
        try
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            await File.WriteAllBytesAsync(path, content);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to write file bytes: {Path}", path);
            throw;
        }
    }

    public bool Exists(string path)
    {
        return File.Exists(path) || Directory.Exists(path);
    }

    public void Delete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            else if (Directory.Exists(path))
            {
                Directory.Delete(path, true);
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to delete: {Path}", path);
            throw;
        }
    }

    public void Copy(string source, string destination)
    {
        try
        {
            var directory = Path.GetDirectoryName(destination);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            File.Copy(source, destination, true);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to copy from {Source} to {Destination}", source, destination);
            throw;
        }
    }

    public void Move(string source, string destination)
    {
        try
        {
            var directory = Path.GetDirectoryName(destination);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            File.Move(source, destination, true);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to move from {Source} to {Destination}", source, destination);
            throw;
        }
    }

    public string GetFileName(string path)
    {
        return Path.GetFileName(path);
    }

    public string GetDirectoryName(string path)
    {
        return Path.GetDirectoryName(path) ?? string.Empty;
    }

    public string Combine(params string[] paths)
    {
        return Path.Combine(paths);
    }
}