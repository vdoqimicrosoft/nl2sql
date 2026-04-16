using System.ComponentModel.DataAnnotations;

namespace NL2SQL.Api.DTOs;

/// <summary>
/// Request payload for NL2SQL natural-language query endpoint (API-001).
/// </summary>
public sealed class Nl2SqlRequest
{
    /// <summary>
    /// Natural-language query string from the user.
    /// </summary>
    /// <example>查询2024年销售额超过10000的用户订单</example>
    [Required(ErrorMessage = "Question is required.")]
    [StringLength(5000, MinimumLength = 1, ErrorMessage = "Question must be between 1 and 5000 characters.")]
    public string Question { get; set; } = string.Empty;

    /// <summary>
    /// Optional maximum number of result rows to return.
    /// If null, uses the default limit configured on the server.
    /// </summary>
    /// <example>100</example>
    public int? MaxRows { get; set; }

    /// <summary>
    /// Optional 1-based page number for paginated results.
    /// Requires PageSize to be set.
    /// </summary>
    public int? Page { get; set; }

    /// <summary>
    /// Number of rows per page when pagination is enabled.
    /// </summary>
    public int? PageSize { get; set; }
}

/// <summary>
/// Response returned by the NL2SQL query endpoint (API-001).
/// </summary>
public sealed class Nl2SqlResponse
{
    /// <summary>
    /// Generated SQL query string.
    /// </summary>
    public string Sql { get; set; } = string.Empty;

    /// <summary>
    /// Query result data as a dynamic object (typically a list of rows).
    /// Null if the query could not be executed.
    /// </summary>
    public object? Data { get; set; }

    /// <summary>
    /// Confidence score for the generated SQL (0.0 to 1.0).
    /// </summary>
    /// <example>0.95</example>
    public double Confidence { get; set; }

    /// <summary>
    /// List of schema elements (tables/columns) used to answer the query.
    /// </summary>
    public List<string> UsedContext { get; set; } = new();

    /// <summary>
    /// Time taken to process the query and execute the SQL, in milliseconds.
    /// </summary>
    public long ExecutionTimeMs { get; set; }

    /// <summary>
    /// Total number of rows returned by the executed query.
    /// </summary>
    public int RowCount { get; set; }

    /// <summary>
    /// Human-readable error message if the query failed.
    /// Null when the query succeeded.
    /// </summary>
    public string? Error { get; set; }

    /// <summary>
    /// Filter metadata for diagnostics.
    /// </summary>
    public FilterMetadata? FilterInfo { get; set; }
}

/// <summary>
/// Metadata produced by the input-filter pipeline for diagnostics and observability.
/// </summary>
public sealed class FilterMetadata
{
    /// <summary>
    /// Detected language of the input.
    /// </summary>
    public string DetectedLanguage { get; set; } = "Unknown";

    /// <summary>
    /// Confidence of the language detection.
    /// </summary>
    public double LanguageConfidence { get; set; }

    /// <summary>
    /// Whether the input was flagged as containing query intent.
    /// </summary>
    public bool HasIntent { get; set; }

    /// <summary>
    /// Percentage of original text retained after denoising (0-100).
    /// </summary>
    public double IntentDensity { get; set; }

    /// <summary>
    /// Tables/columns matched via synonym expansion.
    /// </summary>
    public List<string> MatchedSynonyms { get; set; } = new();

    /// <summary>
    /// Spell corrections applied.
    /// </summary>
    public List<SpellCorrectionInfo> SpellCorrections { get; set; } = new();
}

/// <summary>
/// Represents a single spell correction applied during filtering.
/// </summary>
public sealed class SpellCorrectionInfo
{
    public string Original { get; set; } = string.Empty;
    public string Corrected { get; set; } = string.Empty;
}

/// <summary>
/// Represents a column within a table schema.
/// </summary>
public sealed class ColumnInfo
{
    public string ColumnName { get; set; } = string.Empty;
    public string DataType { get; set; } = string.Empty;
    public bool IsNullable { get; set; }
    public bool IsPrimaryKey { get; set; }
    public bool IsForeignKey { get; set; }
    public string? ReferencedTable { get; set; }
    public string? Description { get; set; }
}

/// <summary>
/// Response for table schema listing endpoint (API-002).
/// </summary>
public sealed class TableSchemaListResponse
{
    public List<TableInfo> Tables { get; set; } = new();
}

/// <summary>
/// Summary information for a single database table.
/// </summary>
public sealed class TableInfo
{
    public string TableName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int ColumnCount { get; set; }
}

/// <summary>
/// Response for single-table schema endpoint (API-003).
/// </summary>
public sealed class TableSchemaResponse
{
    /// <summary>
    /// Canonical table name.
    /// </summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>
    /// CREATE TABLE DDL statement.
    /// </summary>
    public string Ddl { get; set; } = string.Empty;

    /// <summary>
    /// List of columns in the table.
    /// </summary>
    public List<ColumnInfo> Columns { get; set; } = new();
}

/// <summary>
/// Request payload for adding DDL training data (API-004).
/// </summary>
public sealed class TrainingDataDdlRequest
{
    /// <summary>
    /// CREATE TABLE DDL statement.
    /// </summary>
    [Required(ErrorMessage = "Content is required.")]
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Optional natural-language description of this DDL.
    /// </summary>
    /// <example>用户信息表，包含用户名、邮箱和注册时间</example>
    public string? Description { get; set; }
}

/// <summary>
/// Request payload for adding SQL example training data (API-005).
/// </summary>
public sealed class TrainingDataSqlRequest
{
    /// <summary>
    /// Natural-language question that maps to the SQL.
    /// </summary>
    [Required(ErrorMessage = "Question is required.")]
    public string Question { get; set; } = string.Empty;

    /// <summary>
    /// The corresponding SQL query.
    /// </summary>
    [Required(ErrorMessage = "Content is required.")]
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Optional tags for categorization.
    /// </summary>
    public List<string>? Tags { get; set; }
}

/// <summary>
/// Response for training data endpoints.
/// </summary>
public sealed class TrainingDataResponse
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Question { get; set; }
    public List<string>? Tags { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Paginated list response wrapper.
/// </summary>
public sealed class PagedResponse<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}

/// <summary>
/// Generic error response returned by API endpoints.
/// </summary>
public sealed class ApiError
{
    public string Message { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public string? TraceId { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
