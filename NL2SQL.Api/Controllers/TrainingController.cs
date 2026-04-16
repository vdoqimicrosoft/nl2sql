using Microsoft.AspNetCore.Mvc;
using NL2SQL.Api.DTOs;

namespace NL2SQL.Api.Controllers;

/// <summary>
/// Endpoints for managing NL2SQL training data (DDL and SQL examples).
/// </summary>
[ApiController]
[Route("api/training")]
[Produces("application/json")]
public sealed class TrainingController : ControllerBase
{
    private readonly ITrainingDataService _trainingService;
    private readonly ILogger<TrainingController> _logger;

    public TrainingController(ITrainingDataService trainingService, ILogger<TrainingController> logger)
    {
        _trainingService = trainingService;
        _logger = logger;
    }

    /// <summary>
    /// Retrieves all training data with optional pagination (API-007).
    /// </summary>
    /// <param name="page">1-based page number.</param>
    /// <param name="pageSize">Items per page (default 20, max 100).</param>
    /// <param name="type">Optional filter: "ddl" or "sql".</param>
    /// <returns>Paginated list of training data entries.</returns>
    /// <response code="200">Training data retrieved successfully.</response>
    [HttpGet("data")]
    [ProducesResponseType(typeof(PagedResponse<TrainingDataResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllTrainingData(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? type = null)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;
        if (pageSize > 100) pageSize = 100;

        try
        {
            var result = await _trainingService.GetAllAsync(page, pageSize, type);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve training data.");
            return StatusCode(500, new ApiError
            {
                Message = "Failed to retrieve training data.",
                Detail = ex.Message,
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Adds a new DDL training entry (API-004).
    /// </summary>
    /// <param name="request">DDL content and optional description.</param>
    /// <returns>The created training data entry.</returns>
    /// <response code="201">DDL training data added successfully.</response>
    /// <response code="400">Validation error.</response>
    [HttpPost("ddl")]
    [ProducesResponseType(typeof(TrainingDataResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddDdl([FromBody] TrainingDataDdlRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiError
            {
                Message = "Validation failed.",
                Detail = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)),
                TraceId = HttpContext.TraceIdentifier
            });

        try
        {
            var created = await _trainingService.AddDdlAsync(request.Content, request.Description);
            return CreatedAtAction(nameof(GetAllTrainingData), new { id = created.Id }, created);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add DDL training data.");
            return StatusCode(500, new ApiError
            {
                Message = "Failed to add DDL training data.",
                Detail = ex.Message,
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Adds a new SQL-example training entry (API-005).
    /// </summary>
    /// <param name="request">Natural-language question and corresponding SQL.</param>
    /// <returns>The created training data entry.</returns>
    /// <response code="201">SQL training data added successfully.</response>
    /// <response code="400">Validation error.</response>
    [HttpPost("sql")]
    [ProducesResponseType(typeof(TrainingDataResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddSql([FromBody] TrainingDataSqlRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiError
            {
                Message = "Validation failed.",
                Detail = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)),
                TraceId = HttpContext.TraceIdentifier
            });

        try
        {
            var created = await _trainingService.AddSqlExampleAsync(
                request.Question, request.Content, request.Tags);
            return CreatedAtAction(nameof(GetAllTrainingData), new { id = created.Id }, created);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add SQL training data.");
            return StatusCode(500, new ApiError
            {
                Message = "Failed to add SQL training data.",
                Detail = ex.Message,
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Deletes a training data entry by ID (API-008).
    /// </summary>
    /// <param name="id">The training data entry ID.</param>
    /// <returns>No content on success.</returns>
    /// <response code="204">Training data deleted successfully.</response>
    /// <response code="404">Training data entry not found.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTrainingData(int id)
    {
        try
        {
            bool deleted = await _trainingService.DeleteAsync(id);
            if (!deleted)
                return NotFound(new ApiError { Message = $"Training data with ID {id} not found.", TraceId = HttpContext.TraceIdentifier });

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete training data {Id}.", id);
            return StatusCode(500, new ApiError
            {
                Message = "Failed to delete training data.",
                Detail = ex.Message,
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }
}

// ─── Supporting interfaces and models ───────────────────────────────────────

/// <summary>
/// Abstraction for training data management.
/// </summary>
public interface ITrainingDataService
{
    Task<PagedResponse<TrainingDataResponse>> GetAllAsync(int page, int pageSize, string? type = null);
    Task<TrainingDataResponse> AddDdlAsync(string ddl, string? description = null);
    Task<TrainingDataResponse> AddSqlExampleAsync(string question, string sql, List<string>? tags = null);
    Task<bool> DeleteAsync(int id);
}

/// <summary>
/// Real implementation backed by <see cref="NL2SQL.Infrastructure.Rag.ITrainingDataRepository"/>.
/// Maps between API DTOs and Infrastructure domain models.
/// </summary>
public sealed class TrainingDataService : ITrainingDataService
{
    private readonly NL2SQL.Infrastructure.Rag.ITrainingDataRepository _repository;
    private readonly ILogger<TrainingDataService> _logger;

    public TrainingDataService(
        NL2SQL.Infrastructure.Rag.ITrainingDataRepository repository,
        ILogger<TrainingDataService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<PagedResponse<TrainingDataResponse>> GetAllAsync(int page, int pageSize, string? type = null)
    {
        var all = await _repository.GetAllAsync();

        IEnumerable<NL2SQL.Infrastructure.Rag.TrainingData> filtered =
            string.IsNullOrWhiteSpace(type)
                ? all
                : all.Where(d => d.Type.Equals(type, StringComparison.OrdinalIgnoreCase));

        var total = filtered.Count();
        var items = filtered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(MapToResponse)
            .ToList();

        return new PagedResponse<TrainingDataResponse>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<TrainingDataResponse> AddDdlAsync(string ddl, string? description = null)
    {
        var data = await _repository.AddDdlAsync(ddl);
        _logger.LogInformation("Added DDL training entry: {Id}", data.Id);
        return MapToResponse(data);
    }

    public async Task<TrainingDataResponse> AddSqlExampleAsync(string question, string sql, List<string>? tags = null)
    {
        var data = await _repository.AddSqlExampleAsync(question, sql);
        _logger.LogInformation("Added SQL example entry: {Id}", data.Id);
        var response = MapToResponse(data);
        response.Tags = tags;
        return response;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        // API uses int IDs; convert to Guid for repository lookup
        var guid = IntToGuid(id);
        var deleted = await _repository.DeleteAsync(guid);
        if (deleted)
            _logger.LogInformation("Deleted training entry: {Id}", guid);
        return deleted;
    }

    private static TrainingDataResponse MapToResponse(NL2SQL.Infrastructure.Rag.TrainingData data)
    {
        return new TrainingDataResponse
        {
            Id = GuidToInt(data.Id),
            Type = data.Type,
            Content = data.Content,
            Question = data.Question,
            CreatedAt = data.CreatedAt,
            UpdatedAt = data.CreatedAt
        };
    }

    private static int GuidToInt(Guid guid) => guid.GetHashCode();
    private static Guid IntToGuid(int hash) => Guid.Parse($"00000000-0000-0000-0000-{Math.Abs(hash % 1000000):D12}");
}
