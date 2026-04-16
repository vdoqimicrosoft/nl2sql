using System.Text.Json;
using System.Text.Json.Serialization;

namespace NL2SQL.Infrastructure.Rag;

/// <summary>
/// DTO used for JSON serialization and deserialization of training data entries.
/// </summary>
public sealed class TrainingDataDto
{
    /// <summary>Unique identifier for the training data entry.</summary>
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    /// <summary>Type of training data: "ddl", "sql", or "doc".</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    /// <summary>The main content text.</summary>
    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;

    /// <summary>Associated natural language question (for SQL examples).</summary>
    [JsonPropertyName("question")]
    public string? Question { get; set; }

    /// <summary>Creation timestamp.</summary>
    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO for bulk import/export of training data.
/// </summary>
public sealed class TrainingDataExport
{
    /// <summary>Export format version identifier.</summary>
    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";

    /// <summary>Timestamp when the export was generated.</summary>
    [JsonPropertyName("exportedAt")]
    public DateTime ExportedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Total number of entries in this export.</summary>
    [JsonPropertyName("count")]
    public int Count => Entries.Count;

    /// <summary>The training data entries included in this export.</summary>
    [JsonPropertyName("entries")]
    public List<TrainingDataDto> Entries { get; set; } = [];
}

/// <summary>
/// Provides JSON-based batch import and export functionality for the RAG training data repository.
/// </summary>
public static class RagDataExport
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// Exports all training data entries from the repository to a JSON string.
    /// </summary>
    /// <param name="repository">The repository to export from.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A formatted JSON string representing the full export.</returns>
    public static async Task<string> ExportToJsonAsync(
        ITrainingDataRepository repository,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repository);

        var allData = await repository.GetAllAsync(cancellationToken);

        var dto = allData.Select(d => new TrainingDataDto
        {
            Id = d.Id,
            Type = d.Type,
            Content = d.Content,
            Question = d.Question,
            CreatedAt = d.CreatedAt
        }).ToList();

        var export = new TrainingDataExport
        {
            Version = "1.0",
            ExportedAt = DateTime.UtcNow,
            Entries = dto
        };

        return JsonSerializer.Serialize(export, JsonOptions);
    }

    /// <summary>
    /// Exports all training data entries to a JSON file at the specified path.
    /// </summary>
    /// <param name="repository">The repository to export from.</param>
    /// <param name="filePath">The path of the output JSON file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public static async Task ExportToFileAsync(
        ITrainingDataRepository repository,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        var json = await ExportToJsonAsync(repository, cancellationToken);
        await File.WriteAllTextAsync(filePath, json, cancellationToken);
    }

    /// <summary>
    /// Imports training data entries from a JSON string into the repository.
    /// Existing entries with the same ID will be overwritten.
    /// </summary>
    /// <param name="repository">The target repository to import into.</param>
    /// <param name="json">The JSON string to parse.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A result record containing the number of entries imported and any errors encountered.</returns>
    public static async Task<ImportResult> ImportFromJsonAsync(
        ITrainingDataRepository repository,
        string json,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(repository);

        var result = new ImportResult();

        TrainingDataExport? export;
        try
        {
            export = JsonSerializer.Deserialize<TrainingDataExport>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            result.Errors.Add($"JSON parse error: {ex.Message}");
            return result;
        }

        if (export?.Entries == null)
        {
            result.Errors.Add("Invalid export format: null or missing 'entries' property.");
            return result;
        }

        foreach (var dto in export.Entries)
        {
            if (string.IsNullOrWhiteSpace(dto.Type))
            {
                result.Errors.Add($"Entry {dto.Id}: type is required.");
                continue;
            }

            if (!IsValidType(dto.Type))
            {
                result.Errors.Add($"Entry {dto.Id}: unknown type '{dto.Type}'. Expected 'ddl', 'sql', or 'doc'.");
                continue;
            }

            var data = new TrainingData
            {
                Id = dto.Id == Guid.Empty ? Guid.NewGuid() : dto.Id,
                Type = dto.Type.ToLowerInvariant(),
                Content = dto.Content ?? string.Empty,
                Question = dto.Question,
                CreatedAt = dto.CreatedAt == default ? DateTime.UtcNow : dto.CreatedAt
            };

            try
            {
                await repository.AddAsync(data, cancellationToken);
                result.ImportedCount++;
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Entry {dto.Id}: failed to import - {ex.Message}");
            }
        }

        return result;
    }

    /// <summary>
    /// Imports training data entries from a JSON file into the repository.
    /// </summary>
    /// <param name="repository">The target repository to import into.</param>
    /// <param name="filePath">The path of the input JSON file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A result record containing the number of entries imported and any errors.</returns>
    public static async Task<ImportResult> ImportFromFileAsync(
        ITrainingDataRepository repository,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            return new ImportResult { Errors = { $"File not found: {filePath}" } };
        }

        var json = await File.ReadAllTextAsync(filePath, cancellationToken);
        return await ImportFromJsonAsync(repository, json, cancellationToken);
    }

    private static bool IsValidType(string type) =>
        type is "ddl" or "sql" or "doc";

    /// <summary>
    /// Represents the outcome of an import operation.
    /// </summary>
    public sealed class ImportResult
    {
        /// <summary>Number of entries successfully imported.</summary>
        public int ImportedCount { get; set; }

        /// <summary>Any errors or warnings encountered during import.</summary>
        public List<string> Errors { get; set; } = [];

        /// <summary>True if no errors were encountered.</summary>
        public bool Success => Errors.Count == 0;
    }
}
