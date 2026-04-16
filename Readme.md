NL2SQL 系统使用教程

  1. 系统架构

  ┌─────────────────────────────────────────────────────┐
  │  Swagger UI  http://localhost:5000/swagger           │
  └──────────────┬──────────────────────────────────────┘
                 │
      ┌──────────▼──────────┐
      │   nl2sql-api        │  :5000 → :8080
      │   (ASP.NET Core)    │
      │                     │
      │  输入过滤器          │  ← 自然语言问题
      │  LLM + RAG         │  ← 知识库检索
      │  SQL 生成           │
      │  SQL 执行           │
      └──────┬──────────────┘
             │
    ┌────────▼────────┐     ┌─────────────────┐
    │ nl2sql-postgres │     │ litellm-proxy   │
    │ :5432           │     │ :4222           │
    │ (pgvector)      │     │ (LLM 代理)       │
    └─────────────────┘     └─────────────────┘

  ---
  2. 核心接口一览

  ┌──────────────┬──────────┬───────────────────────────┬────────────────────────────┐
  │     接口     │   方法   │           路径            │            说明            │
  ├──────────────┼──────────┼───────────────────────────┼────────────────────────────┤
  │ Swagger UI   │ GET      │ /swagger                  │ API 文档与在线调试         │
  ├──────────────┼──────────┼───────────────────────────┼────────────────────────────┤
  │ 健康检查     │ GET      │ /health                   │ 返回 Healthy               │
  ├──────────────┼──────────┼───────────────────────────┼────────────────────────────┤
  │ 表列表       │ GET      │ /api/schema/tables        │ 获取数据库中所有表         │
  ├──────────────┼──────────┼───────────────────────────┼────────────────────────────┤
  │ 表结构       │ GET      │ /api/schema/tables/{name} │ 获取指定表的 DDL 和列信息  │
  ├──────────────┼──────────┼───────────────────────────┼────────────────────────────┤
  │ NL2SQL 查询  │ POST     │ /api/nl2sql/query         │ 核心接口 - 自然语言转 SQL  │
  ├──────────────┼──────────┼───────────────────────────┼────────────────────────────┤
  │ 过滤器诊断   │ POST     │ /api/nl2sql/filter        │ 查看输入文本经过哪些过滤器 │
  ├──────────────┼──────────┼───────────────────────────┼────────────────────────────┤
  │ 训练数据管理 │ GET/POST │ /api/training/*           │ 管理 RAG 知识库            │
  ├──────────────┼──────────┼───────────────────────────┼────────────────────────────┤
  │ 训练数据列表 │ GET      │ /api/training/data        │ 获取所有训练数据           │
  ├──────────────┼──────────┼───────────────────────────┼────────────────────────────┤
  │ 添加训练数据 │ POST     │ /api/training/data        │ 添加 DDL / SQL 示例 / 文档 │
  ├──────────────┼──────────┼───────────────────────────┼────────────────────────────┤
  │ 删除训练数据 │ DELETE   │ /api/training/data/{id}   │ 删除指定训练数据           │
  └──────────────┴──────────┴───────────────────────────┴────────────────────────────┘

  ---
  3. 快速开始

  Step 1 — 打开 Swagger

  浏览器访问：http://localhost:5000/swagger

  Step 2 — 查看已有表

  展开 Schema → 点击 GET /api/schema/tables → 点击 Try it out → Execute

  // 响应
  {
    "tables": [
      { "tableName": "users", "description": null, "columnCount": 3 },
      { "tableName": "orders", "description": null, "columnCount": 5 }
    ]
  }

  如果返回空数组，说明数据库里还没有表，或者需要先创建。

  Step 3 — 创建测试表（在 postgres 容器里执行）

  docker exec -it nl2sql-postgres psql -U postgres -d nl2sql -c "
  CREATE TABLE users (
      id SERIAL PRIMARY KEY,
      name VARCHAR(100) NOT NULL,
      email VARCHAR(200) NOT NULL,
      created_at TIMESTAMP DEFAULT NOW()
  );

  CREATE TABLE orders (
      id SERIAL PRIMARY KEY,
      user_id INTEGER REFERENCES users(id),
      product VARCHAR(200) NOT NULL,
      amount DECIMAL(10,2) NOT NULL,
      status VARCHAR(50) DEFAULT 'pending',
      created_at TIMESTAMP DEFAULT NOW()
  );

  INSERT INTO users (name, email) VALUES
      ('张三', 'zhangsan@example.com'),
      ('李四', 'lisi@example.com'),
      ('王五', 'wangwu@example.com');

  INSERT INTO orders (user_id, product, amount, status) VALUES
      (1, 'iPhone 15', 6999.00, 'completed'),
      (1, 'AirPods Pro', 1999.00, 'completed'),
      (2, 'MacBook Pro', 12999.00, 'pending'),
      (3, 'iPad Air', 4999.00, 'cancelled');
  "

  再刷新 Swagger 的表列表，就能看到 users 和 orders 了。

  Step 4 — 发送 NL2SQL 查询

  展开 Nl2Sql → 点击 POST /api/nl2sql/query → Try it out

  // Request body
  {
    "question": "查询所有用户的订单，按金额从高到低排列",
    "maxRows": 100
  }

  // Response
  {
    "sql": "SELECT u.name, u.email, o.product, o.amount, o.status, o.created_at\nFROM users u\nJOIN orders o ON u.id =
  o.user_id\nORDER BY o.amount DESC",
    "data": [
      { "name": "李四", "email": "lisi@example.com", "product": "MacBook Pro", "amount": 12999.00, "status": "pending",
  "created_at": "2026-04-16T..." },
      { "name": "张三", "email": "zhangsan@example.com", "product": "iPhone 15", "amount": 6999.00, "status":
  "completed", "..." },
      ...
    ],
    "confidence": 0.95,
    "rowCount": 4,
    "filterInfo": {
      "detectedLanguage": "Chinese",
      "languageConfidence": 0.99,
      "hasIntent": true,
      "intentDensity": 0.8
    }
  }

  ---
  4. 通过 curl 调用

  # 健康检查
  curl http://localhost:5000/health

  # 查看表列表
  curl http://localhost:5000/api/schema/tables

  # 查看某个表的结构
  curl http://localhost:5000/api/schema/tables/orders

  # NL2SQL 查询
  curl -X POST http://localhost:5000/api/nl2sql/query \
    -H "Content-Type: application/json" \
    -d '{"question": "查询2024年订单金额超过5000元的用户"}'

  # 过滤器诊断（不执行 SQL，只看过滤过程）
  curl -X POST http://localhost:5000/api/nl2sql/filter \
    -H "Content-Type: application/json" \
    -d '{"question": "show me all users   with 订单   whose 金额  >  1000"}'

  ---
  5. RAG 知识库（让 SQL 生成更准确）

  系统内置了 RAG（检索增强生成）机制。在知识库里提前存入：
  - DDL — 表结构定义
  - SQL 示例 — 常见查询及对应的 SQL
  - 文档 — 业务术语解释

  这样 LLM 生成 SQL 时会参考这些上下文，大幅提升准确率。

  5.1 添加训练数据

  // POST /api/training/data
  // 添加一条 DDL
  {
    "category": "ddl",
    "content": "CREATE TABLE orders (\n  id SERIAL PRIMARY KEY,\n  user_id INTEGER REFERENCES users(id),\n  product
  VARCHAR(200) NOT NULL,\n  amount DECIMAL(10,2) NOT NULL,\n  status VARCHAR(50) DEFAULT 'pending',\n  created_at
  TIMESTAMP DEFAULT NOW()\n);",
    "description": "订单表，记录用户的购买订单"
  }

  // 添加 SQL 示例
  {
    "category": "sql_example",
    "content": "SELECT u.name, COUNT(o.id) as order_count, SUM(o.amount) as total\nFROM users u\nLEFT JOIN orders o ON
  u.id = o.user_id\nGROUP BY u.id, u.name\nHAVING COUNT(o.id) > 3",
    "description": "统计每个用户的订单数量和总金额"
  }

  // 添加业务文档
  {
    "category": "document",
    "content": "VIP用户定义：累计消费金额超过10000元的用户视为VIP用户，享受9折优惠。",
    "description": "VIP用户定义"
  }

  5.2 查询训练数据

  GET /api/training/data                    # 全部
  GET /api/training/data?category=ddl        # 只看 DDL
  GET /api/training/data?category=sql_example

  5.3 删除训练数据

  DELETE /api/training/data/{id}

  ---
  6. 过滤器诊断

  用于调试输入文本的处理过程：

  POST /api/nl2sql/filter
  {
    "question": "show  me  all  users who  have  pending orders"
  }

  返回每个过滤步骤的结果：
  - 语言检测（中文/英文）
  - 意图识别
  - 拼写纠正
  - 同义词展开
  - 无意义词移除

  ---
  7. NL2SQL 响应字段说明

  ┌─────────────────┬──────────┬────────────────────────┐
  │      字段       │   类型   │          说明          │
  ├─────────────────┼──────────┼────────────────────────┤
  │ sql             │ string   │ 生成的 SQL 语句        │
  ├─────────────────┼──────────┼────────────────────────┤
  │ data            │ array    │ SQL 执行结果（行数据） │
  ├─────────────────┼──────────┼────────────────────────┤
  │ confidence      │ float    │ 置信度 0~1             │
  ├─────────────────┼──────────┼────────────────────────┤
  │ rowCount        │ int      │ 返回行数               │
  ├─────────────────┼──────────┼────────────────────────┤
  │ usedContext     │ string[] │ RAG 检索到的相关知识   │
  ├─────────────────┼──────────┼────────────────────────┤
  │ error           │ string?  │ 错误信息（如果有）     │
  ├─────────────────┼──────────┼────────────────────────┤
  │ filterInfo      │ object   │ 输入过滤的元数据       │
  ├─────────────────┼──────────┼────────────────────────┤
  │ executionTimeMs │ long     │ 执行耗时（毫秒）       │
  └─────────────────┴──────────┴────────────────────────┘

  ---
  8. SQL 执行安全

  系统内置了 SQL 安全校验：
  - 只允许 SELECT 语句（DML 白名单）
  - 检查危险关键字（DROP、DELETE、TRUNCATE、INSERT、UPDATE 等会被拒绝）
  - 表名/列名白名单校验（需在 appsettings.json 配置 AllowedTables）
  - 最大返回行数限制（MaxResultRows，默认 1000）

  如果 SQL 被安全模块拒绝，响应示例：

  {
    "sql": "DELETE FROM users",
    "data": null,
    "error": "SQL validation failed: DML statement not allowed: DELETE",
    "confidence": 0.0,
    "rowCount": 0
  }

  ---
  9. LLM 配置（.env 文件）

  # LLM 代理地址（当前用的是本地的 litellm-proxy）
  ANTHROPIC_URL=https://df.dawnloadai.com:8443
  ANTHROPIC_API_KEY=sk-8280d09061fb194ebfa18cfcf7a7d53fd32beaf74545cb6fa67d1f2a228ea86d
  ANTHROPIC_MODEL=MiniMax-M2.7-highspeed

  # 数据库
  POSTGRES_HOST=postgres
  POSTGRES_DB=nl2sql
  POSTGRES_USER=postgres
  POSTGRES_PASSWORD=postgres

  # 日志（Seq 暂时禁用）
  SEQ_PORT=45342

  # 开发环境（Production 时 Swagger 不自动加载）
  ASPNETCORE_ENVIRONMENT=Development
  API_PORT=5000

  ---
  10. 常用运维命令

  # 查看所有容器状态
  docker ps --format '{{.Names}}: {{.Status}}'

  # 查看 API 日志
  docker logs -f nl2sql-api

  # 重启 API
  docker compose up -d --build nl2sql-api

  # 完全重启所有服务
  docker compose down && docker compose up -d

  # 连接数据库
  docker exec -it nl2sql-postgres psql -U postgres -d nl2sql

  # 清理所有容器和数据卷（慎用）
  docker compose down -v

  ---
  11. 最佳实践

  1. 先构建知识库 — 在正式使用前，通过 /api/training/data 批量导入业务相关的 DDL 和 SQL 示例，RAG 会自动检索相关内容辅助
   LLM 生成
  2. 用过滤器诊断调试 — 遇到 SQL 生成异常时，先用 /api/nl2sql/filter 看输入是否被正确处理
  3. 生产环境切换 — 确认一切正常后，把 .env 里 ASPNETCORE_ENVIRONMENT 改成 Production，这样 Swagger 需要手动访问
  4. 限制返回行数 — 通过 maxRows 参数控制返回数据量，防止查询过大的表