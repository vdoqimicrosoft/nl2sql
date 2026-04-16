using System.Text;

namespace NL2SQL.Infrastructure.Rag;

/// <summary>
/// Provides utilities for automatically extracting DDL (Data Definition Language) statements
/// from database metadata (table names, column definitions, and relationships).
/// </summary>
public static class DdlExtractor
{
    /// <summary>
    /// Generates a CREATE TABLE DDL statement from structured table metadata.
    /// </summary>
    /// <param name="tableName">The name of the table.</param>
    /// <param name="columns">A collection of column definitions, each as a tuple of (columnName, dataType, isNullable, isPrimaryKey, defaultValue).</param>
    /// <param name="schema">Optional schema name.</param>
    /// <returns>A formatted CREATE TABLE DDL string.</returns>
    public static string ExtractCreateTable(
        string tableName,
        IEnumerable<(string ColumnName, string DataType, bool IsNullable, bool IsPrimaryKey, string? DefaultValue)> columns,
        string? schema = null)
    {
        if (string.IsNullOrWhiteSpace(tableName))
            throw new ArgumentException("Table name cannot be null or empty.", nameof(tableName));

        var sb = new StringBuilder();
        string fullName = string.IsNullOrWhiteSpace(schema)
            ? tableName
            : $"{schema}.{tableName}";

        sb.AppendLine($"CREATE TABLE {fullName} (");

        var columnLines = new List<string>();
        var primaryKeys = new List<string>();

        foreach (var col in columns)
        {
            var parts = new List<string> { $"    {col.ColumnName} {col.DataType}" };

            if (!col.IsNullable)
                parts.Add("NOT NULL");
            else
                parts.Add("NULL");

            if (!string.IsNullOrWhiteSpace(col.DefaultValue))
                parts.Add($"DEFAULT {col.DefaultValue}");

            if (col.IsPrimaryKey)
                primaryKeys.Add(col.ColumnName);

            columnLines.Add(string.Join(" ", parts));
        }

        sb.AppendLine(string.Join(",\n", columnLines));

        if (primaryKeys.Count > 0)
        {
            sb.AppendLine($",    PRIMARY KEY ({string.Join(", ", primaryKeys)})");
        }

        sb.AppendLine(");");
        return sb.ToString();
    }

    /// <summary>
    /// Generates a series of DDL statements from a collection of table metadata objects.
    /// </summary>
    /// <param name="tables">A dictionary mapping table names to their column metadata.</param>
    /// <param name="schema">Optional schema name applied to all tables.</param>
    /// <returns>A single multi-statement DDL string.</returns>
    public static string ExtractAllTables(
        IDictionary<string, IEnumerable<(string ColumnName, string DataType, bool IsNullable, bool IsPrimaryKey, string? DefaultValue)>> tables,
        string? schema = null)
    {
        var statements = new List<string>();

        foreach (var table in tables)
        {
            var ddl = ExtractCreateTable(table.Key, table.Value, schema);
            statements.Add(ddl);
        }

        return string.Join("\n\n", statements);
    }

    /// <summary>
    /// Parses an existing CREATE TABLE DDL string and extracts column information.
    /// </summary>
    /// <param name="ddl">The CREATE TABLE DDL string to parse.</param>
    /// <returns>A list of column tuples extracted from the DDL.</returns>
    public static List<(string ColumnName, string DataType, bool IsNullable, bool IsPrimaryKey)> ParseCreateTable(string ddl)
    {
        var columns = new List<(string ColumnName, string DataType, bool IsNullable, bool IsPrimaryKey)>();

        if (string.IsNullOrWhiteSpace(ddl))
            return columns;

        // Simple regex-based extraction of column definitions
        var columnPattern = new System.Text.RegularExpressions.Regex(
            @"^\s{4}([\w`\[\]]+)\s+([\w\(\)\[\]\s]+?)(\s+NOT\s+NULL)?(\s+PRIMARY\s+KEY)?",
            System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        foreach (System.Text.RegularExpressions.Match match in columnPattern.Matches(ddl))
        {
            string colName = match.Groups[1].Value.Trim('`', '[', ']');
            string dataType = match.Groups[2].Value.Trim();
            bool isNullable = string.IsNullOrEmpty(match.Groups[3].Value);
            bool isPrimaryKey = !string.IsNullOrEmpty(match.Groups[4].Value);

            columns.Add((colName, dataType, isNullable, isPrimaryKey));
        }

        return columns;
    }
}
