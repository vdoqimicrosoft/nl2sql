namespace NL2SQL.Core.Interfaces;

/// <summary>
/// Defines the contract for providing prompt variants for A/B testing.
/// </summary>
public interface IAbTestPromptProvider
{
    /// <summary>
    /// Gets the current active prompt version.
    /// </summary>
    string CurrentVersion { get; }

    /// <summary>
    /// Gets all available prompt versions.
    /// </summary>
    IReadOnlyList<string> GetVersions();

    /// <summary>
    /// Gets the prompt template for a specific version.
    /// </summary>
    /// <param name="version">The prompt version identifier.</param>
    /// <returns>The prompt template string.</returns>
    string GetPromptTemplate(string version);

    /// <summary>
    /// Selects a prompt version for a given request (can use weighted selection).
    /// </summary>
    /// <param name="requestId">The unique request identifier for consistent assignment.</param>
    /// <returns>The selected prompt version.</returns>
    string SelectVersion(string requestId);
}
