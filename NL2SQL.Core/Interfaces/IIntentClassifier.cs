using NL2SQL.Core.Models;

namespace NL2SQL.Core.Interfaces;

/// <summary>
/// Defines the contract for classifying user intent from natural language questions.
/// </summary>
public interface IIntentClassifier
{
    /// <summary>
    /// Classifies the intent of a user question.
    /// </summary>
    /// <param name="question">The natural language question.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The classified intent.</returns>
    Task<IntentClassification> ClassifyAsync(string question, CancellationToken ct = default);
}
