using System.Text.RegularExpressions;

namespace NL2SQL.Infrastructure.Database;

/// <summary>
/// SEC-002/003/004/005: Comprehensive SQL statement validator.
/// Validates DML whitelist, dangerous keywords, table/column whitelists, and LIMIT.
/// </summary>
public partial class SqlValidator : ISqlValidator
{
    private readonly SecuritySettings _settings;

    // DB-002: DML statements that are never permitted
    private static readonly HashSet<string> ForbiddenDml = new(StringComparer.OrdinalIgnoreCase)
    {
        "INSERT", "UPDATE", "DELETE", "TRUNCATE",
        "DROP", "ALTER", "CREATE", "GRANT", "REVOKE", "EXEC", "EXECUTE"
    };

    // SEC-003: Dangerous keyword patterns (SQL injection signatures)
    private static readonly DangerousPattern[] DangerousPatterns = new DangerousPattern[]
    {
        new(@";\s*--",                                     "Inline comment sequence (;--)"),
        new(@"/\*[\s\S]*?\*/",                             "Block comment (/* */)"),
        new(@"'\s*(OR|AND)\s+'?\d",                         "OR/AND injection pattern"),
        new(@"xp_",                                         "Extended stored procedure (xp_)"),
        new(@"sp_executesql",                              "sp_executesql call"),
        new(@"exec\s*\(\s*@",                              "Dynamic exec with variable"),
        new(@"waitfor\s+delay",                            "Time-based blind injection (WAITFOR DELAY)"),
        new(@"pg_sleep",                                   "PostgreSQL sleep injection (pg_sleep)"),
        new(@"convert\s*\(",                               "Type-conversion injection probe"),
        new(@"cast\s*\(",                                  "Type-cast injection probe"),
        new(@"concat\s*\(",                                "String-concatenation injection probe"),
        new(@"(union\s+select|union\s+all\s+select)",      "UNION SELECT injection"),
    };

    // SEC-004 / SEC-005: Table and column references extracted from the query
    [GeneratedRegex(@"(?:FROM|JOIN\s+\w+\s+AS\s*\w+|UPDATE|INTO)\s+([\""\`\[]?[\w]+[\""\`\]]?)", RegexOptions.IgnoreCase)]
    private static partial Regex TableRefRegex();

    [GeneratedRegex(@"SELECT\s+(?:DISTINCT\s+)?(.+?)\s+FROM", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex SelectColumnsRegex();

    public SqlValidator(SecuritySettings settings)
    {
        if (settings is null)
            throw new ArgumentNullException(nameof(settings));
        _settings = settings;
    }

    /// <inheritdoc />
    public SqlValidationResult Validate(string sql)
    {
        var result = new SqlValidationResult { IsValid = true };

        if (string.IsNullOrWhiteSpace(sql))
        {
            result.IsValid = false;
            result.Errors.Add("SQL statement is empty.");
            return result;
        }

        var normalised = sql.Trim();

        // SEC-002: DML whitelist
        if (!ValidateDmlAllowed(normalised, result))
            return result;

        // SEC-003: Dangerous keyword / injection pattern detection
        ValidateDangerousPatterns(normalised, result);
        if (!result.IsValid)
            return result;

        // SEC-004: Table name whitelist
        ValidateTableNames(normalised, result);
        if (!result.IsValid)
            return result;

        // SEC-005: Column name whitelist
        ValidateColumnNames(normalised, result);

        // SEC-009: LIMIT check
        ValidateLimit(normalised, result);

        return result;
    }

    /// <summary>
    /// SEC-002: Ensures the statement contains only SELECT (optionally with WITH clause).
    /// </summary>
    private bool ValidateDmlAllowed(string sql, SqlValidationResult result)
    {
        var upper = sql.ToUpperInvariant();
        var leading = upper.TrimStart();

        // Allow CTEs (WITH ... SELECT)
        if (leading.StartsWith("WITH "))
        {
            // Strip WITH clause and re-evaluate
            var afterWith = leading[5..];
            var selectIdx = afterWith.IndexOf("SELECT", StringComparison.Ordinal);
            if (selectIdx < 0)
            {
                result.IsValid = false;
                result.Errors.Add("WITH clause must contain a SELECT statement.");
                return false;
            }
            upper = afterWith[selectIdx..].TrimStart();
        }

        // Must start with SELECT
        if (!upper.StartsWith("SELECT"))
        {
            result.IsValid = false;
            result.Errors.Add("Only SELECT statements are allowed.");
            return false;
        }

        // Check for forbidden DML keywords anywhere in the statement
        foreach (var keyword in ForbiddenDml)
        {
            var pattern = $@"\b{Regex.Escape(keyword)}\b";
            if (Regex.IsMatch(upper, pattern, RegexOptions.IgnoreCase))
            {
                result.IsValid = false;
                result.Errors.Add($"Forbidden keyword '{keyword}' detected. DML operations are not permitted.");
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// SEC-003: Scans for injection-signature patterns.
    /// </summary>
    private void ValidateDangerousPatterns(string sql, SqlValidationResult result)
    {
        foreach (var dp in DangerousPatterns)
        {
            if (dp.Regex.IsMatch(sql))
            {
                result.IsValid = false;
                result.Errors.Add($"Dangerous pattern detected: {dp.Description}.");
                return;
            }
        }
    }

    /// <summary>
    /// SEC-004: Validates that all referenced table names appear in the whitelist.
    /// </summary>
    private void ValidateTableNames(string sql, SqlValidationResult result)
    {
        if (_settings.AllowedTables.Count == 0)
            return; // No restriction configured

        var matches = TableRefRegex().Matches(sql);
        foreach (Match m in matches)
        {
            var tableName = m.Groups[1].Value
                .Trim('"', '`', '[', ']')
                .ToLowerInvariant();

            if (!_settings.AllowedTables.Any(t => t.Equals(tableName, StringComparison.OrdinalIgnoreCase)))
            {
                result.IsValid = false;
                result.Errors.Add($"Table '{tableName}' is not in the allowed list.");
                return;
            }
        }
    }

    /// <summary>
    /// SEC-005: Validates that all column names referenced in the SELECT clause appear
    /// in the column whitelist.
    /// </summary>
    private void ValidateColumnNames(string sql, SqlValidationResult result)
    {
        if (_settings.AllowedColumns.Count == 0)
            return; // No restriction configured

        var match = SelectColumnsRegex().Match(sql);
        if (!match.Success)
            return; // Cannot parse columns; let the DB handle errors

        var columnText = match.Groups[1].Value;
        var referenced = ExtractColumnIdentifiers(columnText);

        foreach (var col in referenced)
        {
            if (!_settings.AllowedColumns.Any(c => c.Equals(col, StringComparison.OrdinalIgnoreCase)))
            {
                result.IsValid = false;
                result.Errors.Add($"Column '{col}' is not in the allowed list.");
                return;
            }
        }
    }

    /// <summary>
    /// SEC-009: Checks that a LIMIT clause is present and warns if it is very large.
    /// </summary>
    private void ValidateLimit(string sql, SqlValidationResult result)
    {
        var upper = sql.ToUpperInvariant();
        if (!upper.Contains(" LIMIT "))
        {
            result.Warnings.Add("Query has no LIMIT clause. A default limit will be applied.");
            return;
        }

        var limitMatch = Regex.Match(sql, @"LIMIT\s+(\d+)", RegexOptions.IgnoreCase);
        if (limitMatch.Success && int.TryParse(limitMatch.Groups[1].Value, out var limit))
        {
            if (limit > _settings.MaxResultRows)
                result.Warnings.Add($"LIMIT {limit} exceeds configured maximum ({_settings.MaxResultRows}). The result will be truncated.");
        }
    }

    /// <summary>
    /// Splits a SELECT column list (including *, expressions, aliases) into individual
    /// simple identifiers.
    /// </summary>
    private static IEnumerable<string> ExtractColumnIdentifiers(string columnList)
    {
        // Very simple tokenizer: split on commas, then strip aliases (AS X / alias) and
        // functions / expressions, keeping only the last word identifier.
        foreach (var segment in columnList.Split(','))
        {
            var trimmed = segment.Trim();

            // Remove "table.column" prefix
            var dot = trimmed.LastIndexOf('.');
            if (dot >= 0)
                trimmed = trimmed[(dot + 1)..];

            // Strip "AS alias" or trailing alias
            var asIdx = trimmed.LastIndexOf(" AS ", StringComparison.OrdinalIgnoreCase);
            if (asIdx >= 0)
                trimmed = trimmed[..asIdx].Trim();

            // Remove function calls, *, parentheses
            if (trimmed.Equals("*") || trimmed.Length == 0)
                continue;

            var identifier = Regex.Match(trimmed, @"^([a-zA-Z_][a-zA-Z0-9_]*)").Value;
            if (!string.IsNullOrEmpty(identifier))
                yield return identifier;
        }
    }

    private sealed record DangerousPattern
    {
        public Regex Regex { get; }
        public string Description { get; }

        public DangerousPattern(string pattern, string description)
        {
            Regex = new Regex(pattern, RegexOptions.Compiled | RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(200));
            Description = description;
        }
    }
}
