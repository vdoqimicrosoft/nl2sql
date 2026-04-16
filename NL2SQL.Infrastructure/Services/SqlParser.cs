using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using NL2SQL.Core.Interfaces;
using NL2SQL.Core.Models;

namespace NL2SQL.Core.Services;

/// <summary>
/// Parses SQL queries to extract table names, column names, and keywords.
/// Uses regex-based analysis since we are not tied to a specific SQL parser library.
/// </summary>
public partial class SqlParser : ISqlParser
{
    private readonly ILogger<SqlParser> _logger;

    public SqlParser(ILogger<SqlParser> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public SqlParseResult Parse(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
        {
            return new SqlParseResult { IsValid = false, ErrorMessage = "SQL string is null or empty." };
        }

        var result = new SqlParseResult { IsValid = true };

        try
        {
            // Extract SQL keywords
            result.Keywords = ExtractKeywords(sql);

            // Extract table names from FROM and JOIN clauses
            result.TableNames = ExtractTableNames(sql);

            // Extract column names from SELECT and WHERE clauses
            result.ColumnNames = ExtractColumnNames(sql);

            _logger.LogDebug(
                "Parsed SQL: {TableCount} tables, {ColumnCount} columns, {KeywordCount} keywords",
                result.TableNames.Count, result.ColumnNames.Count, result.Keywords.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse SQL: {Sql}", sql);
            result.IsValid = false;
            result.ErrorMessage = ex.Message;
        }

        return result;
    }

    /// <inheritdoc />
    public bool IsSelectOnly(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
            return false;

        var normalized = sql.Trim().ToUpperInvariant();

        // Must start with SELECT
        if (!normalized.StartsWith("SELECT"))
            return false;

        // Prohibited mutation keywords
        var prohibited = new[]
        {
            "INSERT", "UPDATE", "DELETE", "DROP", "TRUNCATE",
            "ALTER", "CREATE", "GRANT", "REVOKE", "EXECUTE",
            "MERGE", "CALL"
        };

        foreach (var keyword in prohibited)
        {
            // Use word boundary check to avoid false positives
            if (WordBoundaryContains(normalized, keyword))
            {
                _logger.LogWarning("Prohibited keyword '{Keyword}' found in SQL", keyword);
                return false;
            }
        }

        return true;
    }

    private static bool WordBoundaryContains(string text, string keyword)
    {
        var pattern = $@"\b{Regex.Escape(keyword)}\b";
        return Regex.IsMatch(text, pattern);
    }

    private static List<string> ExtractKeywords(string sql)
    {
        var keywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var knownKeywords = new[]
        {
            "SELECT", "FROM", "WHERE", "JOIN", "LEFT", "RIGHT", "INNER", "OUTER",
            "FULL", "CROSS", "ON", "AND", "OR", "NOT", "IN", "EXISTS", "BETWEEN",
            "LIKE", "IS", "NULL", "AS", "ORDER", "BY", "GROUP", "HAVING", "LIMIT",
            "OFFSET", "UNION", "INTERSECT", "EXCEPT", "DISTINCT", "ALL",
            "CASE", "WHEN", "THEN", "ELSE", "END", "WITH", "OVER", "PARTITION",
            "COUNT", "SUM", "AVG", "MIN", "MAX", "COALESCE", "CAST", "EXTRACT"
        };

        var pattern = string.Join("|", knownKeywords.Select(k => Regex.Escape(k)));
        var matches = Regex.Matches(sql, $@"\b({pattern})\b", RegexOptions.IgnoreCase);

        foreach (Match match in matches)
        {
            keywords.Add(match.Value.ToUpperInvariant());
        }

        return keywords.OrderBy(k => k).ToList();
    }

    private static List<string> ExtractTableNames(string sql)
    {
        var tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalized = sql.ToUpperInvariant();

        // Pattern for table references: FROM table_name [alias], JOIN table_name [alias]
        var fromPattern = @"(?:FROM|JOIN|INNER\s+JOIN|LEFT\s+JOIN|RIGHT\s+JOIN|FULL\s+JOIN|CROSS\s+JOIN)\s+(\w+)";
        var aliasPattern = @"(?:AS\s+)?(\w+)";

        var fromMatches = Regex.Matches(normalized, fromPattern, RegexOptions.IgnoreCase);
        foreach (Match match in fromMatches)
        {
            var tableName = match.Groups[1].Value;
            if (!IsSqlKeyword(tableName))
                tables.Add(tableName);
        }

        // Also extract subqueries (less precise)
        var subqueryPattern = @"\(\s*SELECT\s+.*?\)\s+(?:AS\s+)?(\w+)";
        var subqueryMatches = Regex.Matches(normalized, subqueryPattern, RegexOptions.Singleline);
        foreach (Match match in subqueryMatches)
        {
            var alias = match.Groups[1].Value;
            tables.Add($"subquery:{alias}");
        }

        return tables.OrderBy(t => t).ToList();
    }

    private static List<string> ExtractColumnNames(string sql)
    {
        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalized = sql.ToUpperInvariant();

        // Extract from SELECT clause (excluding SELECT itself)
        var selectPattern = @"SELECT\s+(.*?)\s+FROM";
        var selectMatch = Regex.Match(normalized, selectPattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);
        if (selectMatch.Success)
        {
            var selectClause = selectMatch.Groups[1].Value;
            // Split by comma, but not inside parentheses
            var colParts = Regex.Split(selectClause, @",\s*(?![^()]*\))");
            foreach (var part in colParts)
            {
                var trimmed = part.Trim();
                // Handle "table.column" format
                if (trimmed.Contains('.'))
                {
                    var col = trimmed.Split('.').Last();
                    if (!IsSqlKeyword(col) && !col.StartsWith("'") && !col.StartsWith("("))
                        columns.Add(col);
                }
                // Handle aliased columns: column AS alias
                else if (trimmed.Contains(" AS "))
                {
                    var aliasPart = trimmed.Split(new[] { " AS " }, StringSplitOptions.None).Last();
                    var alias = aliasPart.Trim();
                    if (!IsSqlKeyword(alias))
                        columns.Add(alias);
                }
                // Simple column name
                else if (!IsSqlKeyword(trimmed) && !trimmed.StartsWith("'") && !trimmed.StartsWith("("))
                {
                    columns.Add(trimmed);
                }
            }
        }

        // Extract from WHERE clause
        var wherePattern = @"WHERE\s+(.*?)(?:GROUP|ORDER|LIMIT|UNION|$)";
        var whereMatch = Regex.Match(normalized, wherePattern, RegexOptions.IgnoreCase | RegexOptions.Singleline);
        if (whereMatch.Success)
        {
            var whereClause = whereMatch.Groups[1].Value;
            // Extract column names from conditions
            var conditionPattern = @"(\w+)\s*(?:=|<|>|<=|>=|<>|!=|\s+LIKE|\s+IN|\s+BETWEEN|\s+IS)";
            var conditionMatches = Regex.Matches(whereClause, conditionPattern, RegexOptions.IgnoreCase);
            foreach (Match match in conditionMatches)
            {
                var col = match.Groups[1].Value;
                if (!IsSqlKeyword(col) && !col.All(char.IsDigit))
                    columns.Add(col);
            }
        }

        return columns.OrderBy(c => c).ToList();
    }

    private static bool IsSqlKeyword(string word)
    {
        var keywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "SELECT", "FROM", "WHERE", "JOIN", "LEFT", "RIGHT", "INNER", "OUTER",
            "FULL", "CROSS", "ON", "AND", "OR", "NOT", "IN", "EXISTS", "BETWEEN",
            "LIKE", "IS", "NULL", "AS", "ORDER", "BY", "GROUP", "HAVING", "LIMIT",
            "OFFSET", "UNION", "INTERSECT", "EXCEPT", "DISTINCT", "ALL", "CASE",
            "WHEN", "THEN", "ELSE", "END", "WITH", "OVER", "PARTITION", "TRUE",
            "FALSE", "ASC", "DESC", "NULLS", "FIRST", "LAST", "COUNT", "SUM",
            "AVG", "MIN", "MAX", "COALESCE", "CAST", "EXTRACT", "NOW", "CURRENT"
        };
        return keywords.Contains(word);
    }
}
