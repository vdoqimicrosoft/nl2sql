namespace NL2SQL.Infrastructure.Rag;

/// <summary>
/// Provides mathematical utility functions for vector operations used in similarity calculations.
/// </summary>
public static class CosineSimilarity
{
    /// <summary>
    /// Computes the cosine similarity between two vectors.
    /// </summary>
    /// <param name="vectorA">The first vector.</param>
    /// <param name="vectorB">The second vector.</param>
    /// <returns>The cosine similarity score between -1.0 and 1.0. Returns 0.0 for empty vectors.</returns>
    public static double Compute(double[] vectorA, double[] vectorB)
    {
        if (vectorA == null || vectorB == null || vectorA.Length == 0 || vectorB.Length == 0)
            return 0.0;

        double dotProduct = 0.0;
        double normA = 0.0;
        double normB = 0.0;
        int length = Math.Min(vectorA.Length, vectorB.Length);

        for (int i = 0; i < length; i++)
        {
            dotProduct += vectorA[i] * vectorB[i];
            normA += vectorA[i] * vectorA[i];
            normB += vectorB[i] * vectorB[i];
        }

        // Account for remaining dimensions in longer vector
        for (int i = length; i < vectorA.Length; i++) normA += vectorA[i] * vectorA[i];
        for (int i = length; i < vectorB.Length; i++) normB += vectorB[i] * vectorB[i];

        double denominator = Math.Sqrt(normA) * Math.Sqrt(normB);
        return denominator == 0.0 ? 0.0 : dotProduct / denominator;
    }

    /// <summary>
    /// Computes the Euclidean (L2) norm of a vector.
    /// </summary>
    /// <param name="vector">The input vector.</param>
    /// <returns>The L2 norm of the vector.</returns>
    public static double L2Norm(double[] vector)
    {
        if (vector == null || vector.Length == 0)
            return 0.0;

        double sum = 0.0;
        foreach (var v in vector)
            sum += v * v;

        return Math.Sqrt(sum);
    }

    /// <summary>
    /// Normalizes a vector to unit length (L2 norm = 1.0).
    /// </summary>
    /// <param name="vector">The input vector.</param>
    /// <returns>A new normalized vector, or an empty array if the input is null or empty.</returns>
    public static double[] Normalize(double[] vector)
    {
        if (vector == null || vector.Length == 0)
            return [];

        var result = new double[vector.Length];
        double norm = L2Norm(vector);
        if (norm == 0.0)
            return result;

        for (int i = 0; i < vector.Length; i++)
            result[i] = vector[i] / norm;

        return result;
    }
}
