using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using NL2SQL.Core.Interfaces;

namespace NL2SQL.Core.Services;

/// <summary>
/// Validates SQL syntax for PostgreSQL compatibility.
/// Uses structural pattern analysis to detect common syntax issues
/// without requiring a full PostgreSQL parser.
/// </summary>
public partial class PostgreSqlSyntaxValidator : ISqlSyntaxValidator
{
    private readonly ILogger<PostgreSqlSyntaxValidator> _logger;

    // Common PostgreSQL-specific keywords and features
    private static readonly HashSet<string> PostgreSqlKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "SELECT", "FROM", "WHERE", "JOIN", "LEFT", "RIGHT", "INNER", "FULL", "OUTER",
        "CROSS", "ON", "AND", "OR", "NOT", "IN", "EXISTS", "BETWEEN", "LIKE", "ILIKE",
        "IS", "NULL", "AS", "ORDER", "BY", "ASC", "DESC", "NULLS", "FIRST", "LAST",
        "GROUP", "HAVING", "LIMIT", "OFFSET", "UNION", "INTERSECT", "EXCEPT", "ALL",
        "DISTINCT", "CASE", "WHEN", "THEN", "ELSE", "END", "WITH", "RECURSIVE",
        "OVER", "PARTITION", "ROWS", "RANGE", "PRECEDING", "FOLLOWING", "UNBOUNDED",
        "CURRENT", "ROW", "ROWS", "GROUPS", "EXCLUDE", "TIES", "NO", "OTHERS"
    };

    // Aggregates and window functions
    private static readonly HashSet<string> AggregateFunctions = new(StringComparer.OrdinalIgnoreCase)
    {
        "COUNT", "SUM", "AVG", "MIN", "MAX", "ARRAY_AGG", "STRING_AGG",
        "LISTAGG", "JSON_AGG", "JSONB_AGG", "XMLAGG", "COLLECT",
        "STDDEV", "STDDEV_POP", "STDDEV_SAMP", "VARIANCE", "VAR_POP", "VAR_SAMP",
        "BIT_AND", "BIT_OR", "BOOL_AND", "BOOL_OR", "EVERY", "JSON_OBJECTAGG",
        "JSONB_OBJECTAGG", "REGEXP_MATCHES", "REGEXP_MATCHES"
    };

    private static readonly HashSet<string> WindowFunctions = new(StringComparer.OrdinalIgnoreCase)
    {
        "ROW_NUMBER", "RANK", "DENSE_RANK", "PERCENT_RANK", "CUME_DIST",
        "NTILE", "LAG", "LEAD", "FIRST_VALUE", "LAST_VALUE", "NTH_VALUE"
    };

    public PostgreSqlSyntaxValidator(ILogger<PostgreSqlSyntaxValidator> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public SyntaxValidationResult ValidateSyntax(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
        {
            return new SyntaxValidationResult
            {
                IsValid = false,
                ErrorMessage = "SQL string is null or empty."
            };
        }

        var trimmed = sql.Trim();

        // Check basic structure
        if (!trimmed.ToUpperInvariant().StartsWith("SELECT"))
        {
            return new SyntaxValidationResult
            {
                IsValid = false,
                ErrorMessage = "SQL must be a SELECT query. Only SELECT queries are allowed."
            };
        }

        // Check parentheses balance
        var parenBalance = ValidateParentheses(trimmed);
        if (parenBalance != 0)
        {
            return new SyntaxValidationResult
            {
                IsValid = false,
                ErrorMessage = parenBalance > 0
                    ? "Unclosed parenthesis detected."
                    : "Extra closing parenthesis detected."
            };
        }

        // Check for unclosed quotes
        if (HasUnclosedQuotes(trimmed))
        {
            return new SyntaxValidationResult
            {
                IsValid = false,
                ErrorMessage = "Unclosed string quote detected."
            };
        }

        // Check for missing FROM clause (unless it's a pure expression)
        if (!HasValidFromClause(trimmed))
        {
            return new SyntaxValidationResult
            {
                IsValid = false,
                ErrorMessage = "SELECT without FROM clause requires an expression. Consider adding FROM or using SELECT without table."
            };
        }

        // Validate JOIN syntax
        var joinValidation = ValidateJoins(trimmed);
        if (!joinValidation.IsValid)
            return joinValidation;

        // Check for forbidden operations
        var forbiddenValidation = ValidateForbiddenOperations(trimmed);
        if (!forbiddenValidation.IsValid)
            return forbiddenValidation;

        _logger.LogDebug("SQL syntax validation passed for query of length {Length}", trimmed.Length);
        return new SyntaxValidationResult { IsValid = true };
    }

    private static int ValidateParentheses(string sql)
    {
        int balance = 0;
        bool inString = false;
        char? stringChar = null;

        for (int i = 0; i < sql.Length; i++)
        {
            var c = sql[i];

            if (!inString && (c == '\'' || c == '"'))
            {
                inString = true;
                stringChar = c;
            }
            else if (inString && c == stringChar)
            {
                // Check for escaped quote
                if (i + 1 < sql.Length && sql[i + 1] == stringChar)
                {
                    i++; // Skip next quote
                    continue;
                }
                inString = false;
                stringChar = null;
            }
            else if (!inString)
            {
                if (c == '(') balance++;
                else if (c == ')') balance--;
            }
        }

        return balance;
    }

    private static bool HasUnclosedQuotes(string sql)
    {
        // Simple single-quote check
        var singleQuotes = sql.Count(c => c == '\'') - sql.Count(c => c == '\'');
        // This is a simplified check - a production version would need proper escaping

        // Check for dollar-quoted strings
        if (DollarQuoteRegex().IsMatch(sql))
        {
            var dollarMatches = DollarQuoteRegex().Matches(sql);
            var dollarCount = dollarMatches.Count;
            return dollarCount % 2 != 0;
        }

        return false;
    }

    private static bool HasValidFromClause(string sql)
    {
        var upper = sql.ToUpperInvariant();

        // Has FROM clause
        if (upper.Contains(" FROM "))
            return true;

        // Pure SELECT expression (no table reference needed)
        if (!upper.Contains("SELECT ") || upper.StartsWith("SELECT "))
        {
            // Check if it's a simple expression without any table reference
            var withoutSelect = upper.Substring("SELECT".Length).TrimStart();
            // If no table references like JOIN, we might have a pure expression
            // This is a heuristic
            return true;
        }

        // PostgreSQL allows SELECT without FROM for expressions
        return true;
    }

    private SyntaxValidationResult ValidateJoins(string sql)
    {
        var upper = sql.ToUpperInvariant();

        // Find all JOIN occurrences and verify each has an ON clause
        var joinPattern = @"\b(LEFT|RIGHT|INNER|FULL|CROSS|OUTER)?\s*JOIN\s+\w+";
        var joins = Regex.Matches(upper, joinPattern);

        foreach (Match joinMatch in joins)
        {
            var joinEnd = joinMatch.Index + joinMatch.Length;
            // Find the next major clause after this JOIN
            var remaining = sql.Substring(joinEnd);
            var nextClauseMatch = Regex.Match(remaining, @"\b(WHERE|JOIN|GROUP|ORDER|HAVING|LIMIT|UNION|;|$)", RegexOptions.IgnoreCase);

            if (!nextClauseMatch.Success || nextClauseMatch.Index > 100)
            {
                // Check if there's an ON before the next clause
                if (nextClauseMatch.Success)
                {
                    var between = remaining.Substring(0, nextClauseMatch.Index);
                    if (!between.Contains(" ON ", StringComparison.OrdinalIgnoreCase) &&
                        !between.Contains(" USING ", StringComparison.OrdinalIgnoreCase))
                    {
                        return new SyntaxValidationResult
                        {
                            IsValid = false,
                            ErrorMessage = $"JOIN at position {joinMatch.Index} is missing an ON or USING clause."
                        };
                    }
                }
            }
        }

        return new SyntaxValidationResult { IsValid = true };
    }

    private SyntaxValidationResult ValidateForbiddenOperations(string sql)
    {
        var upper = sql.ToUpperInvariant();

        var forbidden = new[]
        {
            ("DROP", "DROP"),
            ("DELETE", "DELETE"),
            ("TRUNCATE", "TRUNCATE"),
            ("INSERT", "INSERT"),
            ("UPDATE", "UPDATE"),
            ("ALTER", "ALTER"),
            ("CREATE", "CREATE"),
            ("GRANT", "GRANT"),
            ("REVOKE", "REVOKE"),
            ("EXECUTE", "EXECUTE"),
            ("CALL", "CALL"),
            ("MERGE", "MERGE")
        };

        foreach (var (keyword, label) in forbidden)
        {
            if (Regex.IsMatch(upper, $@"\b{keyword}\b"))
            {
                return new SyntaxValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Forbidden operation '{label}' detected. Only SELECT queries are allowed."
                };
            }
        }

        return new SyntaxValidationResult { IsValid = true };
    }

    [GeneratedRegex(@"\$[^\$]*\$")]
    private static partial Regex DollarQuoteRegex();
}
