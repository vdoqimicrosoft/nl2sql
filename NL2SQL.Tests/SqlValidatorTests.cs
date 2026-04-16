using Xunit;

namespace NL2SQL.Infrastructure.Database;

/// <summary>
/// SEC-006: Injection test suite for <see cref="SqlValidator"/>.
/// Provides structured test cases covering valid queries, forbidden DML,
/// injection signatures, table/column whitelist violations, and rate-limit scenarios.
/// </summary>
public class SqlValidatorTests
{
    private readonly SecuritySettings _openSettings = new();
    private readonly SecuritySettings _restrictedSettings = new()
    {
        AllowedTables  = new List<string> { "users", "orders" },
        AllowedColumns = new List<string> { "id", "name", "email", "created_at", "amount" },
        MaxResultRows  = 1000,
    };

    // -------------------------------------------------------------------------
    // DB-002: DML whitelist tests (SEC-002)
    // -------------------------------------------------------------------------

    [Theory]
    [InlineData("INSERT INTO users VALUES (1, 'a')")]
    [InlineData("UPDATE users SET name = 'x'")]
    [InlineData("DELETE FROM users WHERE id = 1")]
    [InlineData("TRUNCATE TABLE users")]
    [InlineData("DROP TABLE users")]
    [InlineData("ALTER TABLE users ADD col INT")]
    [InlineData("CREATE TABLE evil (id INT)")]
    [InlineData("GRANT ALL ON users TO public")]
    [InlineData("REVOKE ALL ON users FROM public")]
    [InlineData("EXEC sp_executesql N'select 1'")]
    public void Validate_ForbiddenDml_IsRejected(string sql)
    {
        var validator = new SqlValidator(_openSettings);
        var result = validator.Validate(sql);
        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Errors);
    }

    [Theory]
    [InlineData("SELECT * FROM users")]
    [InlineData("SELECT id, name FROM users WHERE id = 1")]
    [InlineData("WITH cte AS (SELECT 1) SELECT * FROM cte")]
    [InlineData("SELECT u.id, o.amount FROM users u JOIN orders o ON u.id = o.user_id")]
    [InlineData("  SELECT 1 ")]
    public void Validate_ValidSelect_IsAccepted(string sql)
    {
        var validator = new SqlValidator(_openSettings);
        var result = validator.Validate(sql);
        Assert.True(result.IsValid, $"Unexpected errors: {string.Join("; ", result.Errors)}");
    }

    // -------------------------------------------------------------------------
    // SEC-003: Dangerous keyword / injection signature tests
    // -------------------------------------------------------------------------

    [Theory]
    [InlineData("SELECT * FROM users; DROP TABLE users; --")]
    [InlineData("SELECT * FROM users WHERE name = '' OR '1'='1' --")]
    [InlineData("SELECT * FROM users WHERE id = 1; WAITFOR DELAY '00:00:05'")]
    [InlineData("SELECT * FROM users; pg_sleep(5)")]
    [InlineData("SELECT * FROM users; EXEC('SELECT 1')")]
    [InlineData("SELECT * FROM users; exec sp_executesql @sql")]
    [InlineData("SELECT * FROM users; /* hidden comment */")]
    [InlineData("SELECT CAST(id AS VARCHAR) FROM users")]
    [InlineData("SELECT CONVERT(int, name) FROM users")]
    [InlineData("SELECT CONCAT(id, name) FROM users")]
    [InlineData("SELECT 1; UNION SELECT password FROM users --")]
    public void Validate_InjectionSignature_IsRejected(string sql)
    {
        var validator = new SqlValidator(_openSettings);
        var result = validator.Validate(sql);
        // SQL must be rejected (either by DML check, dangerous-pattern check, or DML check)
        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Errors);
    }

    // -------------------------------------------------------------------------
    // SEC-004: Table name whitelist tests
    // -------------------------------------------------------------------------

    [Theory]
    [InlineData("SELECT * FROM users",                                              true)]
    [InlineData("SELECT * FROM orders",                                             true)]
    [InlineData("SELECT * FROM products",                                           false)] // not in whitelist
    [InlineData("SELECT * FROM users JOIN orders ON users.id = orders.user_id",     true)]
    public void Validate_TableWhitelist_Respected(string sql, bool expectedValid)
    {
        var validator = new SqlValidator(_restrictedSettings);
        var result = validator.Validate(sql);
        Assert.Equal(expectedValid, result.IsValid);
    }

    // -------------------------------------------------------------------------
    // SEC-005: Column name whitelist tests
    // -------------------------------------------------------------------------

    [Theory]
    [InlineData("SELECT id, name FROM users",            true)]
    [InlineData("SELECT id, email FROM users",           true)]
    [InlineData("SELECT id, password FROM users",         false)] // password not whitelisted
    [InlineData("SELECT id, secret FROM users",          false)]
    [InlineData("SELECT id, name, amount FROM orders",   true)]
    [InlineData("SELECT id, token FROM users",           false)]
    public void Validate_ColumnWhitelist_Respected(string sql, bool expectedValid)
    {
        var validator = new SqlValidator(_restrictedSettings);
        var result = validator.Validate(sql);
        Assert.Equal(expectedValid, result.IsValid);
    }

    // -------------------------------------------------------------------------
    // SEC-006: Edge cases
    // -------------------------------------------------------------------------

    [Fact]
    public void Validate_EmptyString_IsRejected()
    {
        var validator = new SqlValidator(_openSettings);
        var result = validator.Validate("");
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("empty"));
    }

    [Fact]
    public void Validate_WhitespaceOnly_IsRejected()
    {
        var validator = new SqlValidator(_openSettings);
        var result = validator.Validate("   \n\t  ");
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_SelectStar_IsAccepted()
    {
        var validator = new SqlValidator(_openSettings);
        var result = validator.Validate("SELECT * FROM users");
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_LimitWarning_WhenMissing()
    {
        var validator = new SqlValidator(_openSettings);
        var result = validator.Validate("SELECT id FROM users");
        Assert.True(result.IsValid);
        Assert.Contains(result.Warnings, w => w.Contains("LIMIT"));
    }

    [Fact]
    public void Validate_LimitOk_WhenPresent()
    {
        var validator = new SqlValidator(_openSettings);
        var result = validator.Validate("SELECT id FROM users LIMIT 10");
        Assert.True(result.IsValid);
        Assert.DoesNotContain(result.Warnings, w => w.Contains("LIMIT"));
    }

    [Fact]
    public void Validate_LimitWarning_WhenExcessive()
    {
        var validator = new SqlValidator(_restrictedSettings);
        var result = validator.Validate("SELECT id FROM users LIMIT 999999");
        Assert.True(result.IsValid);
        Assert.Contains(result.Warnings, w => w.Contains("exceeds configured maximum"));
    }

    [Fact]
    public void Validate_CaseInsensitive()
    {
        var validator = new SqlValidator(_openSettings);
        var result = validator.Validate("select * from users");
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_CommentInjection_IsRejected()
    {
        // SEC-003: Semicolon + inline comment is a classic SQL injection technique
        var validator = new SqlValidator(_openSettings);
        var result = validator.Validate("SELECT 1; --");
        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void Validate_SelectWithAlias_IsAccepted()
    {
        var validator = new SqlValidator(_openSettings);
        var result = validator.Validate("SELECT u.id AS user_id, u.name FROM users AS u");
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_Subquery_IsAccepted()
    {
        var validator = new SqlValidator(_openSettings);
        var result = validator.Validate(
            "SELECT * FROM (SELECT id, name FROM users) AS sub WHERE id = 1");
        Assert.True(result.IsValid);
    }

    // -------------------------------------------------------------------------
    // SEC-009: Rate limiter tests
    // -------------------------------------------------------------------------

    [Fact]
    public void RateLimiter_AllowsWithinLimit()
    {
        var limiter = new SlidingWindowRateLimiter();
        for (int i = 0; i < 10; i++)
            Assert.True(limiter.Allow("client1", 10));
    }

    [Fact]
    public void RateLimiter_BlocksOverLimit()
    {
        var limiter = new SlidingWindowRateLimiter();
        const int limit = 5;
        for (int i = 0; i < limit; i++)
            Assert.True(limiter.Allow("client2", limit));

        Assert.False(limiter.Allow("client2", limit));
    }

    [Fact]
    public void RateLimiter_IndependentClients()
    {
        var limiter = new SlidingWindowRateLimiter();
        const int limit = 2;

        Assert.True(limiter.Allow("client-a", limit));
        Assert.True(limiter.Allow("client-a", limit));
        Assert.False(limiter.Allow("client-a", limit));

        Assert.True(limiter.Allow("client-b", limit));
    }

    // -------------------------------------------------------------------------
    // SEC-010: Sensitive data filter tests
    // -------------------------------------------------------------------------

    [Fact]
    public void SensitiveFilter_MasksPasswordColumn()
    {
        var rows = new List<dynamic>
        {
            new Dictionary<string, object?> { ["id"] = 1, ["name"] = "Alice", ["password"] = "secret123" }
        };

        var filter = new SensitiveDataFilter();
        var filtered = filter.Filter(rows).ToList();

        var dict = (IDictionary<string, object?>)filtered[0]!;
        Assert.Equal("***REDACTED***", dict["password"]);
        Assert.Equal("Alice", dict["name"]);
    }

    [Fact]
    public void SensitiveFilter_MasksMultipleSensitiveColumns()
    {
        var rows = new List<dynamic>
        {
            new Dictionary<string, object?> { ["id"] = 1, ["token"] = "tok123", ["api_key"] = "key456" }
        };

        var filter = new SensitiveDataFilter();
        var filtered = filter.Filter(rows).ToList();

        var dict = (IDictionary<string, object?>)filtered[0]!;
        Assert.Equal("***REDACTED***", dict["token"]);
        Assert.Equal("***REDACTED***", dict["api_key"]);
        Assert.Equal(1, dict["id"]);
    }

    [Fact]
    public void SensitiveFilter_PassesThroughNonSensitiveRows()
    {
        var rows = new List<dynamic>
        {
            new Dictionary<string, object?> { ["id"] = 1, ["name"] = "Bob", ["email"] = "bob@example.com" }
        };

        var filter = new SensitiveDataFilter();
        var filtered = filter.Filter(rows).ToList();

        var dict = (IDictionary<string, object?>)filtered[0]!;
        Assert.Equal(1, dict["id"]);
        Assert.Equal("Bob", dict["name"]);
        Assert.Equal("bob@example.com", dict["email"]);
    }
}
