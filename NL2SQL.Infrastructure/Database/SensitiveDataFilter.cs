namespace NL2SQL.Infrastructure.Database;

/// <summary>
/// SEC-010: Post-execution filter that removes or masks sensitive columns
/// (e.g. password, secret, token) from query results before they are returned
/// to the caller.
/// </summary>
public interface ISensitiveDataFilter
{
    /// <summary>
    /// Filters a collection of dynamic result rows, masking or removing sensitive fields.
    /// </summary>
    /// <param name="rows">Raw result rows from the database.</param>
    /// <returns>A new enumerable with sensitive data masked.</returns>
    IEnumerable<dynamic> Filter(IEnumerable<dynamic> rows);
}

/// <summary>
/// SEC-010: Default implementation that replaces known sensitive column names
/// with a masked placeholder string.
/// </summary>
public class SensitiveDataFilter : ISensitiveDataFilter
{
    private static readonly HashSet<string> SensitiveColumnNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "password",      "passwd",        "pwd",
        "secret",        "token",         "api_key",
        "apikey",        "api_secret",    "access_token",
        "refresh_token", "private_key",   "credential",
        "ssn",           "credit_card",   "card_number",
    };

    /// <inheritdoc />
    public IEnumerable<dynamic> Filter(IEnumerable<dynamic> rows)
    {
        const string Mask = "***REDACTED***";

        foreach (var row in rows)
        {
            // Dynamic objects from Dapper implement IDictionary<string, object>
            if (row is System.Collections.IDictionary dict)
            {
                var dictRow = new Dictionary<string, object?>();
                foreach (var key in dict.Keys)
                {
                    var colName = key?.ToString() ?? string.Empty;
                    dictRow[colName] = SensitiveColumnNames.Contains(colName) ? Mask : dict[key];
                }
                yield return dictRow;
            }
            else
            {
                yield return row;
            }
        }
    }
}
