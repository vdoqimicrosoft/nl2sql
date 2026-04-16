using Microsoft.Extensions.Logging;
using NL2SQL.Core.Interfaces;
using NL2SQL.Core.Models;

namespace NL2SQL.Core.Services;

/// <summary>
/// Handles generation failures by providing fallback responses
/// and determining when retries should be attempted.
/// </summary>
public class FallbackHandler : IFallbackHandler
{
    private readonly ILogger<FallbackHandler> _logger;

    /// <summary>
    /// Maximum number of retry attempts before giving up.
    /// </summary>
    public int MaxRetries { get; }

    public FallbackHandler(ILogger<FallbackHandler> logger, int maxRetries = 3)
    {
        _logger = logger;
        MaxRetries = maxRetries;
    }

    /// <inheritdoc />
    public Task<SqlGenerationResponse> HandleFailureAsync(
        SqlGenerationRequest request,
        Exception error,
        CancellationToken ct = default)
    {
        _logger.LogError(error, "Handling generation failure for question: {Question}", request.Question);

        var response = new SqlGenerationResponse
        {
            Sql = string.Empty,
            Confidence = 0.0,
            IsSuccess = false,
            UsedContext = new List<string>(),
            Warnings = new List<string>()
        };

        // Categorize the error and provide appropriate messaging
        var errorMessage = error.Message.ToLowerInvariant();

        if (errorMessage.Contains("syntax"))
        {
            response.ErrorMessage = "SQL syntax validation failed. The generated query contained syntax errors.";
            response.Warnings.Add("请尝试重新描述您的问题，使用更简单的表达方式。");
        }
        else if (errorMessage.Contains("timeout") || errorMessage.Contains("cancelled"))
        {
            response.ErrorMessage = "Generation timed out. The LLM service did not respond in time.";
            response.Warnings.Add("LLM 服务响应超时，请稍后重试。");
        }
        else if (errorMessage.Contains("no valid sql") || errorMessage.Contains("extracted"))
        {
            response.ErrorMessage = "No valid SQL could be extracted from the LLM response.";
            response.Warnings.Add("模型未能生成有效的 SQL，请尝试用更具体的语言描述您的问题。");
        }
        else if (errorMessage.Contains("select"))
        {
            response.ErrorMessage = "The generated query was not a valid SELECT statement.";
            response.Warnings.Add("系统只允许生成 SELECT 查询，检测到非法的查询类型。");
        }
        else if (error is OperationCanceledException)
        {
            response.ErrorMessage = "The request was cancelled.";
            response.Warnings.Add("请求已被取消。");
        }
        else
        {
            response.ErrorMessage = $"Generation failed: {error.Message}";
            response.Warnings.Add("生成失败，请稍后重试或联系管理员。");
        }

        // Add context about how to improve the question
        response.Warnings.Add("提示: 请尽量提供具体的表名、列名和筛选条件，以提高生成质量。");

        _logger.LogWarning(
            "Fallback response created for question '{Question}': {ErrorMessage}",
            request.Question,
            response.ErrorMessage);

        return Task.FromResult(response);
    }

    /// <inheritdoc />
    public bool ShouldRetry(int attemptCount)
    {
        var shouldRetry = attemptCount < MaxRetries;
        _logger.LogDebug(
            "Retry check: attempt {Attempt}/{Max}, shouldRetry={ShouldRetry}",
            attemptCount, MaxRetries, shouldRetry);
        return shouldRetry;
    }
}
