using System.IO.Compression;
using Microsoft.Extensions.Logging;
using PCRadio.Services.Interfaces;

namespace PCRadio.Services;

public class ArchiveExtractService : IArchiveExtractService
{
    private const long MAX_ARCHIVE_SIZE_BYTES = 25L * 1024 * 1024;
    private const long MAX_EXPANDED_SIZE_BYTES = 512L * 1024 * 1024;
    private const long MAX_JSON_SIZE_BYTES = 256L * 1024 * 1024;
    private const int MAX_ARCHIVE_ENTRIES = 10_000;

    private readonly ILogger<ArchiveExtractService> _logger;

    public ArchiveExtractService(ILogger<ArchiveExtractService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<string> ExtractArchiveAsync(string archivePath, string archivePassword)
    {
        if (string.IsNullOrWhiteSpace(archivePath))
        {
            _logger.LogError("ExtractArchiveAsync called with empty archivePath");
            throw new ArgumentException("archivePath must not be null or empty", nameof(archivePath));
        }

        if (archivePassword is null)
        {
            _logger.LogWarning("ExtractArchiveAsync called with null archivePassword");
            archivePassword = string.Empty;
        }

        var fileInfo = new FileInfo(archivePath);
        if (!fileInfo.Exists)
        {
            _logger.LogError("Archive file not found: {ArchivePath}", archivePath);
            throw new FileNotFoundException("Archive file not found", archivePath);
        }

        if (fileInfo.Length > MAX_ARCHIVE_SIZE_BYTES)
        {
            throw new InvalidDataException(
                $"Archive exceeds the maximum allowed size of {MAX_ARCHIVE_SIZE_BYTES} bytes.");
        }

        var outputPath = Path.ChangeExtension(fileInfo.FullName, ".json");
        var archiveDirectory = fileInfo.DirectoryName
            ?? throw new InvalidOperationException("Archive directory could not be determined.");
        var temporaryOutputPath = Path.Combine(
            archiveDirectory,
            $".{Guid.NewGuid():N}.json.extracting");

        var outputDirectory = Path.GetDirectoryName(outputPath);
        try
        {
            if (!string.IsNullOrEmpty(outputDirectory))
                Directory.CreateDirectory(outputDirectory);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create output directory: {OutputDirectory}", outputDirectory);
            throw;
        }

        try
        {
            _logger.LogInformation("Extracting archive: {ArchivePath}", archivePath);

            var jsonEntry = await Task.Run(() =>
            {
                using var fileStream = fileInfo.OpenRead();
                using var archive = new ZipArchive(fileStream, ZipArchiveMode.Read, leaveOpen: false);

                if (archive.Entries.Count > MAX_ARCHIVE_ENTRIES)
                {
                    throw new InvalidDataException(
                        $"Archive contains more than the maximum allowed {MAX_ARCHIVE_ENTRIES} entries.");
                }

                ZipArchiveEntry? match = null;
                long totalDeclaredSize = 0;

                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name))
                        continue; // директория

                    totalDeclaredSize += entry.Length;
                    if (totalDeclaredSize > MAX_EXPANDED_SIZE_BYTES)
                    {
                        throw new InvalidDataException(
                            $"Archive expands beyond the maximum allowed size of {MAX_EXPANDED_SIZE_BYTES} bytes.");
                    }

                    if (match is null && entry.FullName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                    {
                        match = entry;
                    }
                }

                if (match is null)
                    return false;

                using var entryStream = string.IsNullOrEmpty(archivePassword)
                    ? match.Open()
                    : match.Open(archivePassword.AsSpan());

                using var fileWriter = new FileStream(
                    temporaryOutputPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 81920,
                    useAsync: false);

                var buffer = new byte[81920];
                long jsonBytesWritten = 0;
                int bytesRead;

                while ((bytesRead = entryStream.Read(buffer)) > 0)
                {
                    jsonBytesWritten += bytesRead;
                    if (jsonBytesWritten > MAX_JSON_SIZE_BYTES)
                    {
                        throw new InvalidDataException(
                            $"JSON entry exceeds the maximum allowed size of {MAX_JSON_SIZE_BYTES} bytes.");
                    }

                    fileWriter.Write(buffer, 0, bytesRead);
                }

                return true;
            });

            if (!jsonEntry)
            {
                _logger.LogError("No JSON file found in archive: {ArchivePath}", archivePath);
                throw new InvalidOperationException($"No JSON file found in archive: {archivePath}");
            }

            File.Move(temporaryOutputPath, outputPath, overwrite: true);
            _logger.LogInformation("Successfully extracted JSON file: {OutputPath}", outputPath);
            return outputPath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting archive: {ArchivePath}", archivePath);

            try
            {
                if (File.Exists(temporaryOutputPath))
                    File.Delete(temporaryOutputPath);
            }
            catch (Exception cleanupEx)
            {
                _logger.LogWarning(cleanupEx, "Failed to delete partial output file: {OutputPath}", temporaryOutputPath);
            }

            throw;
        }
    }
}