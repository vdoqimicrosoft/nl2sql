using System.Text.RegularExpressions;

namespace NL2SQL.Infrastructure.Filters;

/// <summary>
/// Expands user query tokens with database-schema synonyms (FLT-008).
/// Maps colloquial and term variations to canonical table/column names
/// so that the NL2SQL engine can match user vocabulary against the schema.
/// </summary>
public partial class SynonymExpander
{
    // Whole-word boundary for token matching, case-insensitive.
    [GeneratedRegex(@"\b\w+\b", RegexOptions.Compiled | RegexOptions.IgnoreCase)]
    private static partial Regex WordBoundaryRegex();

    /// <summary>
    /// Maps short tokens (abbreviations, pinyin, aliases) to their canonical equivalents.
    /// Key: synonym token found in user query. Value: canonical form used in the schema.
    /// </summary>
    private readonly Dictionary<string, IReadOnlyList<string>> _tokenToCanonical;

    /// <summary>
    /// Full table/column synonym mappings grouped by canonical name.
    /// </summary>
    private readonly Dictionary<string, TableSynonym> _tableMappings;

    /// <summary>
    /// Creates a synonym expander with the default NL2SQL domain mappings
    /// (users, orders, products, inventory).
    /// </summary>
    public SynonymExpander() : this(DefaultMappings()) { }

    /// <param name="mappings">Custom synonym-to-canonical mappings.</param>
    public SynonymExpander(Dictionary<string, TableSynonym> mappings)
    {
        _tableMappings = mappings ?? new Dictionary<string, TableSynonym>(StringComparer.OrdinalIgnoreCase);
        _tokenToCanonical = BuildTokenIndex(_tableMappings);
    }

    /// <summary>
    /// Expands synonyms in the input query by appending canonical forms
    /// in parentheses after each matched token, making the semantic intent
    /// explicit for downstream components.
    /// </summary>
    /// <remarks>
    /// Example: "查用户订单" -> "查用户(user) 订单(order)"
    /// </remarks>
    /// <param name="input">User query text.</param>
    /// <returns>Text with synonym expansions appended inline.</returns>
    public string Expand(string input)
    {
        if (string.IsNullOrWhiteSpace(input) || _tokenToCanonical.Count == 0)
            return input;

        return WordBoundaryRegex().Replace(input, match =>
        {
            string token = match.Value;
            if (_tokenToCanonical.TryGetValue(token, out var canonicals))
            {
                // Append canonical forms in parentheses.
                string expanded = string.Join(" ", canonicals.Select(c => $"({c})"));
                return $"{token}{expanded}";
            }
            return token;
        });
    }

    /// <summary>
    /// Returns all canonical table/column names that were matched by the query.
    /// </summary>
    public IReadOnlyList<string> GetMatchedCanonical(string input)
    {
        var matched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(input))
            return matched.ToList();

        foreach (Match match in WordBoundaryRegex().Matches(input))
        {
            if (_tokenToCanonical.TryGetValue(match.Value, out var canonicals))
            {
                foreach (string c in canonicals)
                    matched.Add(c);
            }
        }

        return matched.ToList();
    }

    /// <summary>
    /// Checks whether the given token matches any known synonym.
    /// </summary>
    public bool IsSynonym(string token)
    {
        return _tokenToCanonical.ContainsKey(token);
    }

    private static Dictionary<string, IReadOnlyList<string>> BuildTokenIndex(
        Dictionary<string, TableSynonym> tableMappings)
    {
        var index = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var tableKvp in tableMappings)
        {
            var canonicals = new List<string> { tableKvp.Key };

            // Add all synonyms for this table.
            foreach (string syn in tableKvp.Value.Synonyms)
            {
                if (!index.ContainsKey(syn))
                    index[syn] = canonicals;
            }

            // Add column synonyms.
            foreach (var colKvp in tableKvp.Value.Columns)
            {
                canonicals.Add($"{tableKvp.Key}.{colKvp.Key}");
                foreach (string colSyn in colKvp.Value)
                {
                    if (!index.ContainsKey(colSyn))
                        index[colSyn] = new List<string> { $"{tableKvp.Key}.{colKvp.Key}" };
                }
            }

            // Register table-level synonyms.
            if (!index.ContainsKey(tableKvp.Key))
                index[tableKvp.Key] = canonicals;
        }

        return index;
    }

    private static Dictionary<string, TableSynonym> DefaultMappings()
    {
        return new Dictionary<string, TableSynonym>(StringComparer.OrdinalIgnoreCase)
        {
            ["users"] = TableSynonym.Create(
                Synonyms: new[] { "用户", "使用者", "user", "accounts", "客户", "customer", "member" },
                Columns: new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["user_id"]   = new[] { "uid", "用户ID", "用户编号", "id" },
                    ["username"]  = new[] { "用户名", "账号", "nickname", "nick", "account_name" },
                    ["email"]     = new[] { "邮箱", "邮件", "mail", "e-mail", "电子邮件" },
                    ["phone"]     = new[] { "手机", "电话", "tel", "mobile", "phonenum" },
                    ["created_at"]= new[] { "创建时间", "注册时间", "register_time", "join_date" },
                    ["status"]    = new[] { "状态", "用户状态", "account_status", "is_active" },
                }),

            ["orders"] = TableSynonym.Create(
                Synonyms: new[] { "订单", "orders", "交易", "purchase", "订单记录" },
                Columns: new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["order_id"]   = new[] { "订单ID", "订单号", "order_no", "oid" },
                    ["user_id"]    = new[] { "用户ID", "下单用户", "uid", "customer_id" },
                    ["amount"]     = new[] { "金额", "总价", "总金额", "total_amount", "sum", "total" },
                    ["created_at"] = new[] { "下单时间", "创建时间", "order_time", "order_date", "下单日期" },
                    ["status"]     = new[] { "订单状态", "status", "订单状态值" },
                    ["product_id"] = new[] { "商品ID", "产品ID", "pid", "产品编号" },
                }),

            ["products"] = TableSynonym.Create(
                Synonyms: new[] { "商品", "产品", "products", "item", "goods", "merchandise" },
                Columns: new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["product_id"]  = new[] { "商品ID", "产品ID", "pid", "产品编号", "item_id" },
                    ["product_name"]= new[] { "商品名称", "产品名", "name", "product_title", "标题" },
                    ["price"]       = new[] { "价格", "单价", "unit_price", "售价", "price" },
                    ["stock"]       = new[] { "库存", "数量", "quantity", "available", "存货" },
                    ["category"]    = new[] { "分类", "类别", "类目", "cat", "type", "kind" },
                    ["description"] = new[] { "描述", "说明", "详情", "detail", "desc" },
                }),

            ["inventory"] = TableSynonym.Create(
                Synonyms: new[] { "库存", "inventory", "仓储", "warehouse" },
                Columns: new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["product_id"]   = new[] { "商品ID", "产品ID", "pid" },
                    ["warehouse_id"] = new[] { "仓库ID", "warehouse_id", "wid" },
                    ["quantity"]     = new[] { "数量", "库存量", "库存数量", "qty", "stock" },
                    ["last_updated"] = new[] { "更新时间", "最后更新", "updated_at", "last_update" },
                }),
        };
    }
}

/// <summary>
/// Holds all synonym mappings for a single canonical table.
/// </summary>
public sealed class TableSynonym
{
    public string[] Synonyms { get; }
    public Dictionary<string, string[]> Columns { get; }

    public TableSynonym(string[] synonyms, Dictionary<string, string[]> columns)
    {
        Synonyms = synonyms ?? Array.Empty<string>();
        Columns = columns ?? new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Static factory that enables named-argument construction syntax. </summary>
    public static TableSynonym Create(string[] Synonyms, Dictionary<string, string[]> Columns)
        => new(Synonyms, Columns);
}
