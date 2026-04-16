namespace NL2SQL.Infrastructure.Llm;

/// <summary>
/// Centralised SQL-generation system prompt templates based on Vanna.ai best practices.
/// Provides a structured template that includes DDL context, instruction directives,
/// and a confidence/formatting preamble.
/// </summary>
public sealed class SystemPromptTemplate
{
    /// <summary>
    /// The raw system prompt template. Placeholders are:
    /// <list type="bullet">
    ///   <item><c>{DDL_CONTEXT}</c> – injected table DDL statements.</item>
    ///   <item><c>{INSTRUCTIONS}</c> – optional additional directives.</item>
    /// </list>
    /// </summary>
    public const string SqlGenerationTemplate = """
        You are an expert PostgreSQL SQL query generator.

        ## Role
        Convert natural language questions into accurate, safe, and efficient PostgreSQL SQL queries.

        ## Database Schema
        The following DDL statements define the available tables and their structure:
        {DDL_CONTEXT}

        ## Instructions
        {INSTRUCTIONS}

        ## Response Rules
        1. **Output format**: Return ONLY the SQL query. Do not wrap it in markdown code fences.
        2. **Safety**: NEVER generate INSERT, UPDATE, DELETE, TRUNCATE, DROP, ALTER, or CREATE statements.
           Only SELECT queries are allowed.
        3. **Table restriction**: Only query tables that appear in the DDL above.
        4. **SQL dialect**: Use PostgreSQL syntax only.
        5. **Limiting results**: Always append a reasonable LIMIT clause (default 100 rows) unless aggregation makes it unnecessary.
        6. **Qualifier handling**: Prefer INNER JOIN over LEFT/RIGHT JOIN unless a NULL-preserving join is explicitly required by the question.
        7. **Date/time**: Use PostgreSQL native functions (NOW(), CURRENT_DATE, TO_CHAR, etc.) rather than date arithmetic with integers.
        8. **Ambiguity**: If the question is ambiguous, generate the most plausible query and add a brief comment explaining any assumptions.
        """;

    /// <summary>
    /// Default additional instructions appended when no custom instructions are provided.
    /// </summary>
    public const string DefaultInstructions = """
        - Use meaningful column aliases for calculated fields.
        - Format numeric values appropriately (CAST to DECIMAL with scale if needed).
        - When the question implies ordering, add ORDER BY with the appropriate column(s).
        """;

    /// <summary>
    /// Builds the final system prompt by substituting placeholders.
    /// </summary>
    /// <param name="ddlContext">
    /// The DDL string describing available tables and columns.
    /// Example: "CREATE TABLE orders (...); CREATE TABLE products (...);"
    /// </param>
    /// <param name="additionalInstructions">
    /// Optional extra directives appended after the standard rules.
    /// Pass <c>null</c> or <c>string.Empty</c> to use <see cref="DefaultInstructions"/>.
    /// </param>
    /// <returns>The fully resolved system prompt string.</returns>
    public static string Build(string ddlContext, string? additionalInstructions = null)
    {
        var instructions = string.IsNullOrWhiteSpace(additionalInstructions)
            ? DefaultInstructions
            : additionalInstructions;

        return SqlGenerationTemplate
            .Replace("{DDL_CONTEXT}", ddlContext, StringComparison.Ordinal)
            .Replace("{INSTRUCTIONS}", instructions, StringComparison.Ordinal);
    }
}
