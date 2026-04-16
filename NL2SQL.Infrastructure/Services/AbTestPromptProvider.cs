using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using NL2SQL.Core.Interfaces;

namespace NL2SQL.Core.Services;

/// <summary>
/// Provides prompt templates for A/B testing different prompt versions.
/// Uses consistent hashing to assign requests to versions for reproducible testing.
/// </summary>
public class AbTestPromptProvider : IAbTestPromptProvider
{
    private readonly ILogger<AbTestPromptProvider> _logger;
    private readonly Dictionary<string, string> _promptTemplates;
    private readonly Dictionary<string, int> _weights;

    public const string VersionV1 = "v1";
    public const string VersionV2 = "v2";
    public const string VersionV3 = "v3";

    /// <summary>
    /// Default prompt template based on Vanna.ai best practices.
    /// </summary>
    private const string DefaultPromptTemplate = @"你是一个 PostgreSQL SQL 专家。用户会用自然语言提问，你需要生成对应的 SQL 查询。

## 数据库表结构 (DDL)
{ddl_context}

## SQL 示例
{sql_examples}

## 注意事项
- 只生成 SELECT 查询，不要生成 INSERT、UPDATE、DELETE
- 使用正确的 PostgreSQL 语法
- 添加适当的 LIMIT 限制结果数量（建议 LIMIT 100）
- 确保 SQL 可以直接执行
{conversation_history}

## 用户问题
{question}

## 生成的 SQL
```sql";

    /// <summary>
    /// Alternative prompt template with more detailed instructions.
    /// </summary>
    private const string DetailedPromptTemplate = @"你是一个 PostgreSQL 数据库专家，擅长将自然语言转换为准确的 SQL 查询。

## 背景
你需要根据用户的问题生成 PostgreSQL 兼容的 SQL 查询语句。

## 数据库模式
{ddl_context}

## 质量标准
1. 只生成 SELECT 查询，禁止生成 INSERT、UPDATE、DELETE、DROP 等操作语句
2. 使用标准的 PostgreSQL 语法
3. 必须包含 LIMIT 子句（默认 LIMIT 100）
4. 优先使用具体的列名而非 SELECT *
5. JOIN 必须有明确的 ON 条件
6. WHERE 条件应该尽可能精确

## Few-shot 示例
{sql_examples}

## 对话历史
{conversation_history}

## 当前问题
{question}

## 输出要求
直接输出 SQL 代码，用 ```sql 代码块 ``` 包裹，不要包含其他解释文字。

## SQL";

    /// <summary>
    /// Minimal prompt template for fast responses.
    /// </summary>
    private const string MinimalPromptTemplate = @"PostgreSQL Expert. Generate a SELECT query for this question.
DDL: {ddl_context}
Context: {conversation_history}
Question: {question}
SQL:";

    public AbTestPromptProvider(ILogger<AbTestPromptProvider> logger)
    {
        _logger = logger;

        _promptTemplates = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [VersionV1] = DefaultPromptTemplate,
            [VersionV2] = DetailedPromptTemplate,
            [VersionV3] = MinimalPromptTemplate
        };

        // Weight distribution: 60% v1, 30% v2, 10% v3
        _weights = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            [VersionV1] = 60,
            [VersionV2] = 30,
            [VersionV3] = 10
        };
    }

    /// <inheritdoc />
    public string CurrentVersion => VersionV1;

    /// <inheritdoc />
    public IReadOnlyList<string> GetVersions() => new List<string> { VersionV1, VersionV2, VersionV3 };

    /// <inheritdoc />
    public string GetPromptTemplate(string version)
    {
        if (string.IsNullOrWhiteSpace(version))
            return DefaultPromptTemplate;

        return _promptTemplates.TryGetValue(version, out var template)
            ? template
            : DefaultPromptTemplate;
    }

    /// <inheritdoc />
    public string SelectVersion(string requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId))
            return CurrentVersion;

        // Use consistent hashing to assign the request to a version
        // This ensures the same requestId always gets the same version
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(requestId));
        var hashValue = Math.Abs(BitConverter.ToInt64(hash, 0));

        var totalWeight = _weights.Values.Sum();
        var normalizedValue = (int)(hashValue % totalWeight);

        var cumulative = 0;
        foreach (var kvp in _weights.OrderBy(x => x.Key))
        {
            cumulative += kvp.Value;
            if (normalizedValue < cumulative)
            {
                _logger.LogDebug("Request {RequestId} assigned to prompt version {Version}", requestId, kvp.Key);
                return kvp.Key;
            }
        }

        return CurrentVersion;
    }
}
