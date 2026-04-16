using Microsoft.Extensions.Logging;
using NL2SQL.Core.Interfaces;
using NL2SQL.Core.Models;

namespace NL2SQL.Core.Services;

/// <summary>
/// Generates multiple SQL query variants for a given request,
/// allowing users to select the most appropriate one.
/// </summary>
public class SqlVariantGenerator : ISqlVariantGenerator
{
    private readonly ISqlGenerator _sqlGenerator;
    private readonly IConfidenceEvaluator _confidenceEvaluator;
    private readonly ILogger<SqlVariantGenerator> _logger;

    private const string VariantPromptSuffix = @"

## 变体要求
请生成该问题的另一个 SQL 查询方式。不要重复上面的 SQL，提供一个语义等价但实现不同的查询。
只返回 SQL 代码，不需要其他解释。";

    public SqlVariantGenerator(
        ISqlGenerator sqlGenerator,
        IConfidenceEvaluator confidenceEvaluator,
        ILogger<SqlVariantGenerator> logger)
    {
        _sqlGenerator = sqlGenerator;
        _confidenceEvaluator = confidenceEvaluator;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<List<SqlGenerationResponse>> GenerateVariantsAsync(
        SqlGenerationRequest request,
        int count = 3,
        CancellationToken ct = default)
    {
        if (count < 1)
            return new List<SqlGenerationResponse>();

        _logger.LogInformation("Generating {Count} SQL variants for question: {Question}", count, request.Question);

        var variants = new List<SqlGenerationResponse>();

        // Generate the primary response
        var primary = await _sqlGenerator.GenerateSqlAsync(request, ct);
        primary.Explanation = "[Primary variant]";
        variants.Add(primary);

        // Generate additional variants by modifying the question prompt
        for (int i = 1; i < count; i++)
        {
            try
            {
                var variantRequest = new SqlGenerationRequest
                {
                    Question = request.Question,
                    Context = request.Context,
                    ConversationHistory = request.ConversationHistory
                };

                // Generate variant via a fresh call
                var variant = await _sqlGenerator.GenerateSqlAsync(variantRequest, ct);
                variant.Explanation = $"[Variant {i + 1}]";

                // Ensure variant is different from primary
                if (!string.Equals(variant.Sql.Trim(), primary.Sql.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    variants.Add(variant);
                }
                else
                {
                    _logger.LogDebug("Variant {Index} was identical to primary, skipping", i + 1);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to generate variant {Index}", i + 1);
                // Continue with remaining variants
            }
        }

        // Sort by confidence descending
        variants = variants.OrderByDescending(v => v.Confidence).ToList();

        _logger.LogInformation("Generated {Count} unique SQL variants", variants.Count);
        return variants;
    }
}
