using System.Text;
using System.Text.RegularExpressions;
using NL2SQL.Core.Interfaces;

namespace NL2SQL.Core.Services;

/// <summary>
/// Formats SQL queries using Dapper-style formatting conventions for readability.
/// </summary>
public partial class SqlFormatter : ISqlFormatter
{
    private static readonly string[] SqlKeywords = new[]
    {
        "SELECT", "FROM", "WHERE", "JOIN", "LEFT JOIN", "RIGHT JOIN",
        "INNER JOIN", "FULL OUTER JOIN", "CROSS JOIN", "LEFT OUTER JOIN",
        "RIGHT OUTER JOIN", "ON", "AND", "OR", "ORDER BY", "GROUP BY",
        "HAVING", "LIMIT", "OFFSET", "UNION", "UNION ALL", "INTERSECT",
        "EXCEPT", "AS", "IN", "EXISTS", "BETWEEN", "LIKE", "IS NULL",
        "IS NOT NULL", "NOT", "DISTINCT", "CASE", "WHEN", "THEN", "ELSE",
        "END", "WITH", "OVER", "PARTITION BY", "ROWS BETWEEN", "RANGE BETWEEN"
    };

    /// <inheritdoc />
    public string Format(string sql, bool uppercaseKeywords = true)
    {
        if (string.IsNullOrWhiteSpace(sql))
            return sql;

        var result = sql.Trim();

        // Normalize whitespace
        result = WhitespaceRegex().Replace(result, " ");
        result = result.Replace("\r\n", "\n").Replace("\n", " ");

        // Add newlines before major clauses
        var clauses = new[] { "SELECT", "FROM", "WHERE", "JOIN", "LEFT JOIN",
            "RIGHT JOIN", "INNER JOIN", "FULL OUTER JOIN", "CROSS JOIN",
            "ORDER BY", "GROUP BY", "HAVING", "LIMIT", "OFFSET",
            "UNION", "INTERSECT", "EXCEPT", "WITH" };

        foreach (var clause in clauses)
        {
            result = Regex.Replace(result, $@"\s+{clause}\s+", $"\n{clause} ", RegexOptions.IgnoreCase);
        }

        // Handle AND/OR at the start of lines (within WHERE)
        result = Regex.Replace(result, @"\n(\s+AND\s+)", "\n$1", RegexOptions.IgnoreCase);
        result = Regex.Replace(result, @"\n(\s+OR\s+)", "\n$1", RegexOptions.IgnoreCase);

        // Handle ON clauses after JOINs
        result = Regex.Replace(result, @"(JOIN\s+\w+)\s+(ON\s+)", "$1\n  $2", RegexOptions.IgnoreCase);

        // Handle ORDER BY, GROUP BY after FROM
        result = Regex.Replace(result, @"(FROM\s+\S+)\s+(ORDER|GROUP)", "$1\n$2", RegexOptions.IgnoreCase);

        // Add indentation for nested conditions
        result = IndentConditions(result);

        // Clean up multiple consecutive blank lines
        result = BlankLineRegex().Replace(result, "\n");

        if (uppercaseKeywords)
        {
            foreach (var keyword in SqlKeywords)
            {
                result = Regex.Replace(result, $@"\b{Regex.Escape(keyword)}\b", keyword, RegexOptions.IgnoreCase);
            }
        }

        return result.Trim();
    }

    private static string IndentConditions(string sql)
    {
        var lines = sql.Split('\n');
        var sb = new StringBuilder();
        var indentLevel = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd();
            var trimmed = line.TrimStart();

            if (string.IsNullOrEmpty(trimmed))
            {
                sb.AppendLine();
                continue;
            }

            // Decrease indent before WHERE/HAVING closes
            if (trimmed.StartsWith("FROM", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("ORDER BY", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("GROUP BY", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("LIMIT", StringComparison.OrdinalIgnoreCase))
            {
                indentLevel = Math.Max(0, indentLevel - 1);
            }

            var indent = new string(' ', indentLevel * 2);
            sb.AppendLine($"{indent}{trimmed}");

            // Increase indent after WHERE
            if (trimmed.StartsWith("WHERE", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("HAVING", StringComparison.OrdinalIgnoreCase))
            {
                indentLevel++;
            }
        }

        return sb.ToString();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex BlankLineRegex();
}
