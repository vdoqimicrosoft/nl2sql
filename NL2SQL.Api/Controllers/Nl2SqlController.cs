using Microsoft.AspNetCore.Mvc;
using NL2SQL.Api.DTOs;
using NL2SQL.Infrastructure.Filters;

namespace NL2SQL.Api.Controllers;

/// <summary>
/// Core NL2SQL query endpoint - converts natural-language questions to SQL.
/// </summary>
[ApiController]
[Route("api/nl2sql")]
[Produces("application/json")]
public sealed class Nl2SqlController : ControllerBase
{
    private readonly InputFilterPipeline _filterPipeline;
    private readonly INl2SqlService _nl2SqlService;
    private readonly ILogger<Nl2SqlController> _logger;

    public Nl2SqlController(
        InputFilterPipeline filterPipeline,
        INl2SqlService nl2SqlService,
        ILogger<Nl2SqlController> logger)
    {
        _filterPipeline = filterPipeline;
        _nl2SqlService = nl2SqlService;
        _logger = logger;
    }

    /// <summary>
    /// Converts a natural-language question to an SQL query and optionally executes it (API-001).
    /// </summary>
    /// <param name="request">The natural-language query request.</param>
    /// <returns>The generated SQL, execution results, and confidence score.</returns>
    /// <response code="200">Query processed successfully.</response>
    /// <response code="400">Invalid or oversized input.</response>
    /// <response code="500">Internal server error during processing.</response>
    [HttpPost("query")]
    [ProducesResponseType(typeof(Nl2SqlResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Query([FromBody] Nl2SqlRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiError
            {
                Message = "Validation failed.",
                Detail = string.Join("; ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)),
                TraceId = HttpContext.TraceIdentifier
            });

        var sw = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            // Run the input filter pipeline.
            var filterResult = _filterPipeline.Process(request.Question);

            if (!filterResult.Success)
            {
                return BadRequest(new ApiError
                {
                    Message = "Input filtering failed.",
                    Detail = filterResult.ErrorMessage,
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            string filteredQuestion = filterResult.FinalOutput ?? request.Question;

            _logger.LogInformation(
                "Processing query: length={OriginalLength}->{FilteredLength}, lang={Lang}, intent={HasIntent}",
                request.Question.Length, filteredQuestion.Length,
                filterResult.DetectedLanguage, filterResult.HasIntent);

            // Call the NL2SQL service.
            var result = await _nl2SqlService.ExecuteQueryAsync(
                filteredQuestion,
                new QueryOptions
                {
                    MaxRows = request.MaxRows,
                    Page = request.Page,
                    PageSize = request.PageSize
                }, HttpContext.RequestAborted);

            sw.Stop();

            return Ok(new Nl2SqlResponse
            {
                Sql = result.Sql,
                Data = result.Data,
                Confidence = result.Confidence,
                UsedContext = result.UsedContext.ToList(),
                ExecutionTimeMs = sw.ElapsedMilliseconds,
                RowCount = result.RowCount,
                Error = result.Error,
                FilterInfo = new FilterMetadata
                {
                    DetectedLanguage = filterResult.DetectedLanguage.ToString(),
                    LanguageConfidence = filterResult.LanguageConfidence,
                    HasIntent = filterResult.HasIntent,
                    IntentDensity = filterResult.IntentDensity,
                    MatchedSynonyms = filterResult.MatchedSynonyms.ToList(),
                    SpellCorrections = filterResult.SpellCorrections
                        .Select(c => new SpellCorrectionInfo { Original = c.Original, Corrected = c.Corrected })
                        .ToList()
                }
            });
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "NL2SQL query failed for: {Question}", request.Question[..Math.Min(100, request.Question.Length)]);
            return StatusCode(500, new ApiError
            {
                Message = "An error occurred while processing the query.",
                Detail = ex.Message,
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Applies only the input-filter pipeline to a question and returns diagnostics (API-001 diagnostic mode).
    /// </summary>
    /// <param name="request">The input to filter.</param>
    /// <returns>Filter pipeline result without executing the query.</returns>
    [HttpPost("filter")]
    [ProducesResponseType(typeof(FilterDiagnosticResponse), StatusCodes.Status200OK)]
    public IActionResult Filter([FromBody] Nl2SqlRequest request)
    {
        var result = _filterPipeline.Process(request.Question);

        return Ok(new FilterDiagnosticResponse
        {
            OriginalInput = result.OriginalInput,
            FinalOutput = result.FinalOutput ?? string.Empty,
            Success = result.Success,
            ErrorMessage = result.ErrorMessage,
            DetectedLanguage = result.DetectedLanguage.ToString(),
            LanguageConfidence = result.LanguageConfidence,
            HasIntent = result.HasIntent,
            IntentDensity = result.IntentDensity,
            RemovedSegments = result.RemovedSegments.ToList(),
            SpellCorrections = result.SpellCorrections
                .Select(c => new SpellCorrectionInfo { Original = c.Original, Corrected = c.Corrected })
                .ToList(),
            MatchedSynonyms = result.MatchedSynonyms.ToList(),
            Steps = result.Steps.Select(s => new FilterStepDto
            {
                FilterName = s.FilterName,
                Passed = s.Passed,
                Detail = s.Detail,
                Timestamp = s.Timestamp
            }).ToList()
        });
    }
}

/// <summary>
/// Diagnostic response from the filter pipeline.
/// </summary>
public sealed class FilterDiagnosticResponse
{
    public string OriginalInput { get; set; } = string.Empty;
    public string FinalOutput { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string DetectedLanguage { get; set; } = "Unknown";
    public double LanguageConfidence { get; set; }
    public bool HasIntent { get; set; }
    public double IntentDensity { get; set; }
    public List<string> RemovedSegments { get; set; } = new();
    public List<SpellCorrectionInfo> SpellCorrections { get; set; } = new();
    public List<string> MatchedSynonyms { get; set; } = new();
    public List<FilterStepDto> Steps { get; set; } = new();
}

public sealed class FilterStepDto
{
    public string FilterName { get; set; } = string.Empty;
    public bool Passed { get; set; }
    public string Detail { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

// ─── Supporting interfaces and models used by the controller ─────────────────

/// <summary>
/// Abstraction for the core NL2SQL execution service.
/// </summary>
public interface INl2SqlService
{
    /// <summary>
    /// Processes a natural language question: generates SQL, optionally validates
    /// and executes it, and returns the results.
    /// </summary>
    /// <param name="question">The filtered natural-language question.</param>
    /// <param name="options">Execution options such as row limits and pagination.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<QueryResult> ExecuteQueryAsync(string question, QueryOptions options, CancellationToken ct = default);
}

/// <summary>
/// Options for query execution.
/// </summary>
public sealed class QueryOptions
{
    /// <summary>
    /// Maximum number of rows to return (maps to LIMIT).
    /// </summary>
    public int? MaxRows { get; init; }

    /// <summary>
    /// Page number for pagination (1-based).
    /// </summary>
    public int? Page { get; init; }

    /// <summary>
    /// Number of rows per page.
    /// </summary>
    public int? PageSize { get; init; }

    /// <summary>
    /// When true, the generated SQL is executed and results returned.
    /// When false, only the SQL text is returned.
    /// </summary>
    public bool Execute { get; init; } = true;
}

/// <summary>
/// Result returned by the NL2SQL service.
/// </summary>
public sealed class QueryResult
{
    /// <summary>Generated (or executed) SQL query text.</summary>
    public string Sql { get; set; } = string.Empty;

    /// <summary>Query execution results, or null if Execute=false.</summary>
    public object? Data { get; set; }

    /// <summary>Confidence score between 0.0 and 1.0.</summary>
    public double Confidence { get; set; }

    /// <summary>RAG context entries used during SQL generation.</summary>
    public IReadOnlyList<string> UsedContext { get; set; } = Array.Empty<string>();

    /// <summary>Number of rows returned from execution.</summary>
    public int RowCount { get; set; }

    /// <summary>Error message if generation or execution failed.</summary>
    public string? Error { get; set; }
}

/// <summary>
/// Real implementation of <see cref="INl2SqlService"/> that wires together
/// the full NL2SQL pipeline: InputFilter → LLM+RAG → SQL Generator → Validator → Executor.
/// </summary>
public sealed class Nl2SqlService : INl2SqlService
{
    private readonly Core.Interfaces.ISqlGenerator _sqlGenerator;
    private readonly Infrastructure.Database.ISqlValidator _sqlValidator;
    private readonly Infrastructure.Database.ISqlExecutor _sqlExecutor;
    private readonly ILogger<Nl2SqlService> _logger;

    public Nl2SqlService(
        Core.Interfaces.ISqlGenerator sqlGenerator,
        Infrastructure.Database.ISqlValidator sqlValidator,
        Infrastructure.Database.ISqlExecutor sqlExecutor,
        ILogger<Nl2SqlService> logger)
    {
        _sqlGenerator = sqlGenerator;
        _sqlValidator = sqlValidator;
        _sqlExecutor = sqlExecutor;
        _logger = logger;
    }

    public async Task<QueryResult> ExecuteQueryAsync(string question, QueryOptions options, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation("Generating SQL for question: {Question}", question);

            // Step 1: Generate SQL using the LLM + RAG pipeline
            var request = new Core.Models.SqlGenerationRequest { Question = question };
            var genResult = await _sqlGenerator.GenerateSqlAsync(request, ct);

            if (!genResult.IsSuccess)
            {
                return new QueryResult
                {
                    Sql = string.Empty,
                    Data = null,
                    Confidence = genResult.Confidence,
                    UsedContext = genResult.UsedContext,
                    RowCount = 0,
                    Error = "SQL generation failed"
                };
            }

            var sql = genResult.Sql;

            // Step 2: Validate SQL safety (DML whitelist, injection patterns, table/column whitelist)
            var validationResult = _sqlValidator.Validate(sql);
            if (!validationResult.IsValid)
            {
                _logger.LogWarning("SQL validation failed: {Error}", validationResult.Errors.FirstOrDefault());
                return new QueryResult
                {
                    Sql = sql,
                    Data = null,
                    Confidence = genResult.Confidence,
                    UsedContext = genResult.UsedContext,
                    RowCount = 0,
                    Error = $"SQL validation failed: {validationResult.Errors.FirstOrDefault()}"
                };
            }

            // Step 3: Execute the SQL (if enabled)
            object? data = null;
            int rowCount = 0;

            if (options.Execute)
            {
                _logger.LogInformation("Executing SQL: {Sql}", sql);

                int offset = 0;
                int limit = options.MaxRows ?? 100;
                if (options.Page > 1 && options.PageSize.HasValue)
                {
                    offset = (options.Page.Value - 1) * options.PageSize.Value;
                    limit = options.PageSize.Value;
                }

                var rows = await _sqlExecutor.ExecuteQueryAsync(sql, limit, offset, ct);
                var rowList = rows.ToList();
                data = rowList;
                rowCount = rowList.Count;

                _logger.LogInformation("SQL executed successfully: {RowCount} rows returned", rowCount);
            }

            return new QueryResult
            {
                Sql = sql,
                Data = data,
                Confidence = genResult.Confidence,
                UsedContext = genResult.UsedContext,
                RowCount = rowCount,
                Error = null
            };
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("NL2SQL query cancelled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "NL2SQL pipeline error for question: {Question}", question);
            return new QueryResult
            {
                Sql = string.Empty,
                Data = null,
                Confidence = 0.0,
                UsedContext = Array.Empty<string>(),
                RowCount = 0,
                Error = ex.Message
            };
        }
    }
}
