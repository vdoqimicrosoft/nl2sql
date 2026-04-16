using System.Linq;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using NL2SQL.Api.DTOs;
using NL2SQL.Infrastructure.Database;

namespace NL2SQL.Api.Controllers;

/// <summary>
/// Endpoints for querying and managing database schema information.
/// </summary>
[ApiController]
[Route("api/schema")]
[Produces("application/json")]
public sealed class SchemaController : ControllerBase
{
    private readonly ISchemaService _schemaService;
    private readonly ILogger<SchemaController> _logger;

    public SchemaController(ISchemaService schemaService, ILogger<SchemaController> logger)
    {
        _schemaService = schemaService;
        _logger = logger;
    }

    /// <summary>
    /// Returns a list of all registered tables (API-002).
    /// </summary>
    /// <returns>List of table summaries.</returns>
    /// <response code="200">Schema list retrieved successfully.</response>
    [HttpGet("tables")]
    [ProducesResponseType(typeof(TableSchemaListResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTables()
    {
        try
        {
            var tables = await _schemaService.GetTablesAsync();
            return Ok(new TableSchemaListResponse { Tables = tables.ToList() });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve schema tables.");
            return StatusCode(500, new ApiError
            {
                Message = "Failed to retrieve schema information.",
                Detail = ex.Message,
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Returns the full DDL and column details for a specific table (API-003).
    /// </summary>
    /// <param name="name">The table name (case-insensitive).</param>
    /// <returns>Table schema including DDL and columns.</returns>
    /// <response code="200">Table schema found.</response>
    /// <response code="404">Table not found.</response>
    [HttpGet("tables/{name}")]
    [ProducesResponseType(typeof(TableSchemaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTableByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new ApiError { Message = "Table name is required.", TraceId = HttpContext.TraceIdentifier });

        try
        {
            var schema = await _schemaService.GetTableSchemaAsync(name);
            if (schema is null)
                return NotFound(new ApiError { Message = $"Table '{name}' not found.", TraceId = HttpContext.TraceIdentifier });

            return Ok(schema);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve schema for table: {TableName}", name);
            return StatusCode(500, new ApiError
            {
                Message = "Failed to retrieve table schema.",
                Detail = ex.Message,
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }
}

// ─── Supporting interfaces and models ───────────────────────────────────────

/// <summary>
/// Abstraction for schema management services.
/// </summary>
public interface ISchemaService
{
    Task<IReadOnlyList<TableInfo>> GetTablesAsync();
    Task<TableSchemaResponse?> GetTableSchemaAsync(string tableName);
}

/// <summary>
/// Real implementation that queries PostgreSQL information_schema for table metadata.
/// </summary>
public sealed class SchemaService : ISchemaService
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<SchemaService> _logger;

    public SchemaService(IDbConnectionFactory connectionFactory, ILogger<SchemaService> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<IReadOnlyList<TableInfo>> GetTablesAsync()
    {
        const string sql = """
            SELECT table_name, obj_description((table_schema || '.' || table_name)::regclass, 'pg_class') AS description
            FROM information_schema.tables
            WHERE table_schema = 'public'
              AND table_type = 'BASE TABLE'
            ORDER BY table_name
            """;

        _logger.LogDebug("Fetching table list from information_schema");

        var conn = await _connectionFactory.CreateConnectionAsync();
        using (conn)
        {
            var rows = await SqlMapper.QueryAsync(conn, new CommandDefinition(sql));
            return rows.Select(r => new TableInfo
            {
                TableName = r.table_name,
                Description = r.description,
                ColumnCount = 0 // populated lazily by GetTableSchemaAsync
            }).ToList();
        }
    }

    public async Task<TableSchemaResponse?> GetTableSchemaAsync(string tableName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);

        var sanitized = tableName.Trim('"', '\'', '`', '[', ']');

        // Verify table exists
        var tableExistsSql = """
            SELECT 1 FROM information_schema.tables
            WHERE table_schema = 'public' AND table_name = @TableName
            """;

        var conn = await _connectionFactory.CreateConnectionAsync();
        using (conn)
        {
            var exists = await SqlMapper.ExecuteScalarAsync<int>(conn,
                new CommandDefinition(tableExistsSql, new { TableName = sanitized }));
            if (exists == 0)
            {
                _logger.LogDebug("Table not found: {TableName}", sanitized);
                return null;
            }

            // Fetch columns
            var columnsSql = """
                SELECT
                    c.column_name,
                    c.data_type,
                    c.is_nullable = 'YES' AS is_nullable,
                    c.column_default,
                    COALESCE(
                        (SELECT COUNT(*) > 0 FROM information_schema.table_constraints tc
                         JOIN information_schema.key_column_usage kcu
                           ON tc.constraint_name = kcu.constraint_name
                         WHERE tc.table_name = c.table_name
                           AND kcu.column_name = c.column_name
                           AND tc.constraint_type = 'PRIMARY KEY'),
                        false
                    ) AS is_primary_key
                FROM information_schema.columns c
                WHERE c.table_schema = 'public' AND c.table_name = @TableName
                ORDER BY c.ordinal_position
                """;

            var columns = await SqlMapper.QueryAsync(conn,
                new CommandDefinition(columnsSql, new { TableName = sanitized }));

            // Fetch foreign keys
            var fkSql = """
                SELECT
                    kcu.column_name,
                    ccu.table_name AS referenced_table,
                    ccu.column_name AS referenced_column
                FROM information_schema.table_constraints tc
                JOIN information_schema.key_column_usage kcu
                  ON tc.constraint_name = kcu.constraint_name
                JOIN information_schema.constraint_column_usage ccu
                  ON tc.constraint_name = ccu.constraint_name
                WHERE tc.table_name = @TableName
                  AND tc.constraint_type = 'FOREIGN KEY'
                """;

            var fks = (await SqlMapper.QueryAsync(conn,
                new CommandDefinition(fkSql, new { TableName = sanitized }))).ToList();

            // Build DDL (PostgreSQL-specific)
            var columnDefs = columns.Select(c => $"  {c.column_name} {c.data_type}{(c.is_nullable != true ? " NOT NULL" : "")}{(c.column_default != null ? $" DEFAULT {c.column_default}" : "")}");
            var ddl = $"CREATE TABLE {sanitized} (\n{string.Join(",\n", columnDefs)}\n);";

            var columnInfos = columns.Select(c =>
            {
                var fk = fks.FirstOrDefault(f => (string)f.column_name == c.column_name);
                return new ColumnInfo
                {
                    ColumnName = c.column_name,
                    DataType = c.data_type,
                    IsNullable = c.is_nullable == true,
                    IsPrimaryKey = c.is_primary_key == true,
                    IsForeignKey = fk != null,
                    ReferencedTable = fk != null ? (string?)fk.referenced_table : null,
                    Description = null
                };
            }).ToList();

            return new TableSchemaResponse
            {
                TableName = sanitized,
                Ddl = ddl,
                Columns = columnInfos
            };
        }
    }
}
