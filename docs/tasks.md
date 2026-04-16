# NL2SQL API - 原子任务拆分清单

## 模块一：项目初始化与配置 (1-15)

### 1.1 项目结构
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 1 | INIT-001 | 创建解决方案 | dotnet new sln，创建NL2SQL.Api和NL2SQL.Core | P0 |
| 2 | INIT-002 | 创建目录结构 | 按Clean Architecture创建Domain/Infrastructure/Api层 | P0 |
| 3 | INIT-003 | 添加NuGet依赖 | 添加Swashbuckle、Npgsql、Dapper、Microsoft.Extensions.Configuration | P0 |
| 4 | INIT-004 | 配置日志框架 | 添加Serilog + Seq集成 | P1 |
| 5 | INIT-005 | 配置环境变量读取 | 实现IOptions模式加载环境配置 | P0 |

### 1.2 配置文件
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 6 | CFG-001 | 创建配置模型 | LlmSettings、DatabaseSettings、AppSettings类 | P0 |
| 7 | CFG-002 | 环境变量配置 | 支持ANTHROPIC_URL、ANTHROPIC_API_KEY、ANTHROPIC_MODEL | P0 |
| 8 | CFG-003 | 数据库连接配置 | 支持POSTGRES_HOST、POSTGRES_DB、POSTGRES_USER、POSTGRES_PASSWORD | P0 |
| 9 | CFG-004 | 配置验证 | 实现IConfigurationValidator，启动时校验必填项 | P1 |
| 10 | CFG-005 | secrets.json示例 | 创建secrets.example.json模板 | P2 |

---

## 模块二：LLM集成 (16-30)

### 2.1 Anthropic API封装
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 11 | LLM-001 | 创建ILLMService接口 | 定义GenerateAsync、StreamGenerateAsync方法 | P0 |
| 12 | LLM-002 | Anthropic客户端 | 实现AnthropicHttpClient，支持OpenAI兼容格式 | P0 |
| 13 | LLM-003 | 消息构建器 | MessageBuilder类，构建Anthropic格式消息 | P0 |
| 14 | LLM-004 | 错误处理 | 实现重试逻辑、429限流处理 | P1 |
| 15 | LLM-005 | 超时配置 | 实现可配置超时设置 | P1 |

### 2.2 Prompt工程
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 16 | LLM-006 | SystemPrompt模板 | 创建SQL生成的系统提示词模板 | P0 |
| 17 | LLM-007 | Prompt参数化 | 支持DDL上下文注入 | P0 |
| 18 | LLM-008 | Few-shot示例 | 实现SQL示例注入机制 | P1 |
| 19 | LLM-009 | Prompt缓存 | 实现Prompt模板缓存 | P2 |
| 20 | LLM-010 | Token计数 | 实现Token使用量统计 | P2 |

### 2.3 模型配置
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 21 | LLM-011 | 模型选择 | 支持动态切换模型名称 | P1 |
| 22 | LLM-012 | Temperature配置 | 支持响应温度参数配置 | P2 |
| 23 | LLM-013 | MaxTokens配置 | 限制最大响应Token数 | P2 |
| 24 | LLM-014 | API健康检查 | 实现LLM连接状态检测 | P1 |

---

## 模块三：RAG系统 (31-45)

### 3.1 向量存储
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 25 | RAG-001 | IVectorStore接口 | 定义AddAsync、SearchAsync、DeleteAsync | P0 |
| 26 | RAG-002 | InMemory向量存储 | 实现内存版向量存储（开发用） | P0 |
| 27 | RAG-003 | PostgreSQL向量存储 | 使用pg_vector实现持久化 | P1 |
| 28 | RAG-004 | 向量模型集成 | 集成本地嵌入模型或调用API | P1 |
| 29 | RAG-005 | 向量化工具类 | TextEmbeddingService实现 | P0 |

### 3.2 知识库管理
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 30 | RAG-006 | ITrainingData仓储 | 定义DDL/SQL/Doc存储接口 | P0 |
| 31 | RAG-007 | DDL训练数据 | AddDdlAsync、GetDdlAsync方法 | P0 |
| 32 | RAG-008 | SQL训练数据 | AddSqlExampleAsync方法 | P0 |
| 33 | RAG-009 | 文档训练数据 | AddDocumentAsync方法 | P1 |
| 34 | RAG-010 | 知识库查询 | SearchContextAsync检索相关上下文 | P0 |

### 3.3 RAG流程
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 35 | RAG-011 | 上下文组装器 | RAGContextBuilder组装DDL+示例+检索结果 | P0 |
| 36 | RAG-012 | 自动DDL提取 | 从数据库自动提取表结构 | P1 |
| 37 | RAG-013 | 相似度检索 | 实现余弦相似度计算 | P1 |
| 38 | RAG-014 | Top-K检索 | 支持检索数量配置 | P2 |
| 39 | RAG-015 | 知识库导入导出 | JSON格式批量导入导出 | P2 |

---

## 模块四：SQL生成 (46-60)

### 4.1 核心生成器
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 40 | GEN-001 | ISqlGenerator接口 | 定义GenerateSqlAsync(nl)方法 | P0 |
| 41 | GEN-002 | SqlGenerator实现 | 调用LLM + RAG生成SQL | P0 |
| 42 | GEN-003 | 生成请求模型 | SqlGenerationRequest { Question, Context } | P0 |
| 43 | GEN-004 | 生成响应模型 | SqlGenerationResponse { Sql, Confidence, UsedContext } | P0 |
| 44 | GEN-005 | SQL解析器 | SqlParser提取表名、列名、关键词 | P1 |

### 4.2 SQL优化
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 45 | GEN-006 | SQL格式化 | 生成SQL的美化输出 | P1 |
| 46 | GEN-007 | SQL解释器 | LLM生成SQL的意图解释 | P2 |
| 47 | GEN-008 | 多轮对话 | 支持对话历史上下文 | P1 |
| 48 | GEN-009 | 意图分类 | 预判用户意图（查询/统计/删除等） | P2 |
| 49 | GEN-010 | SQL变体生成 | 生成多条SQL供选择 | P2 |

### 4.3 质量控制
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 50 | GEN-011 | 置信度评估 | 基于上下文相关性评估SQL质量 | P1 |
| 51 | GEN-012 | 语法校验 | PostgreSQL语法校验 | P1 |
| 52 | GEN-013 | 生成日志 | 记录每次生成的Prompt和Response | P1 |
| 53 | GEN-014 | A/B测试支持 | 支持不同Prompt版本对比 | P2 |
| 54 | GEN-015 | 回退机制 | 生成失败时的降级处理 | P1 |

---

## 模块五：SQL执行与安全 (61-75)

### 5.1 数据库连接
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 55 | DB-001 | IDbConnectionFactory | 数据库连接工厂接口 | P0 |
| 56 | DB-002 | PostgresConnectionFactory | Npgsql连接实现 | P0 |
| 57 | DB-003 | 连接池配置 | 实现连接池管理 | P1 |
| 58 | DB-004 | 连接健康检查 | 数据库连接状态检测 | P1 |
| 59 | DB-005 | 事务支持 | 可选事务执行模式 | P2 |

### 5.2 SQL执行
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 60 | DB-006 | ISqlExecutor接口 | 定义ExecuteAsync(sql)方法 | P0 |
| 61 | DB-007 | QueryExecutor | Dapper执行SELECT查询 | P0 |
| 62 | DB-008 | 结果序列化 | 动态对象转JSON | P0 |
| 63 | DB-009 | 结果限制 | LIMIT限制返回行数 | P0 |
| 64 | DB-010 | 分页支持 | 支持OFFSET/LIMIT分页 | P1 |
| 65 | DB-011 | 执行超时 | SQL执行超时控制 | P1 |

### 5.3 安全防护
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 66 | SEC-001 | ISqlValidator接口 | SQL安全验证器 | P0 |
| 67 | SEC-002 | DML白名单 | 禁止INSERT/UPDATE/DELETE/TRUNCATE/DROP | P0 |
| 68 | SEC-003 | 危险关键字检测 | 检测;、--、/*等SQL注入特征 | P0 |
| 69 | SEC-004 | 表名验证 | 只允许白名单表查询 | P1 |
| 70 | SEC-005 | 列名验证 | 验证列名符合规范 | P1 |
| 71 | SEC-006 | 注入测试套件 | SQL注入测试用例 | P1 |
| 72 | SEC-007 | 执行权限控制 | 限制数据库用户权限 | P2 |
| 73 | SEC-008 | 查询日志审计 | 记录所有执行的SQL | P1 |
| 74 | SEC-009 | 速率限制 | 防DDoS查询限制 | P2 |
| 75 | SEC-010 | 敏感信息过滤 | 密码等字段结果过滤 | P1 |

---

## 模块六：输入/输出过滤 (76-85)

### 6.1 输入过滤
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 76 | FLT-001 | IInputSanitizer接口 | 输入清洗器接口 | P0 |
| 77 | FLT-002 | HTML标签过滤 | 移除<script>等HTML标签 | P0 |
| 78 | FLT-003 | Unicode规范化 | NFKC标准化处理 | P1 |
| 79 | FLT-004 | 长度限制 | 输入最大长度限制 | P0 |
| 80 | FLT-005 | 特殊字符处理 | 转义或移除控制字符 | P1 |

### 6.2 干扰数据处理
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 81 | FLT-006 | 停用词过滤 | 移除"啊"、"呢"等口语化词汇 | P1 |
| 82 | FLT-007 | 拼写纠错 | 基础拼写纠正 | P2 |
| 83 | FLT-008 | 同义词扩展 | 词到表/列名的映射 | P1 |
| 84 | FLT-009 | 意图去噪 | 分离核心查询与装饰性语句 | P1 |
| 85 | FLT-010 | 多语言检测 | 检测并处理非目标语言输入 | P2 |

---

## 模块七：API层 (86-95)

### 7.1 端点定义
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 86 | API-001 | POST /api/nl2sql/query | 自然语言查询端点 | P0 |
| 87 | API-002 | GET /api/schema/tables | 获取表结构列表 | P0 |
| 88 | API-003 | GET /api/schema/tables/{name} | 获取指定表DDL | P0 |
| 89 | API-004 | POST /api/training/ddl | 添加DDL训练数据 | P1 |
| 90 | API-005 | POST /api/training/sql | 添加SQL示例 | P1 |
| 91 | API-006 | GET /api/health | 健康检查端点 | P0 |
| 92 | API-007 | GET /api/training/data | 获取所有训练数据 | P2 |
| 93 | API-008 | DELETE /api/training/{id} | 删除训练数据 | P2 |

### 7.2 Swagger配置
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 94 | API-009 | Swagger配置 | 添加XML注释支持 | P0 |
| 95 | API-010 | 请求/响应示例 | 配置Swagger Example | P1 |

---

## 模块八：测试 (96-105)

### 8.1 单元测试
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 96 | TEST-001 | LLM服务测试 | Mock测试Anthropic调用 | P1 |
| 97 | TEST-002 | SQL生成器测试 | 验证SQL输出格式 | P1 |
| 98 | TEST-003 | SQL安全测试 | 注入攻击测试用例 | P0 |
| 99 | TEST-004 | 输入过滤测试 | 各过滤规则测试 | P1 |
| 100 | TEST-005 | RAG检索测试 | 向量检索准确性 | P1 |

### 8.2 集成测试
| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 101 | TEST-006 | API端到端测试 | 完整查询流程测试 | P1 |
| 102 | TEST-007 | 数据库集成测试 | 真实数据库查询测试 | P1 |
| 103 | TEST-008 | 性能测试 | 并发查询压力测试 | P2 |
| 104 | TEST-009 | LLM模拟器 | 开发环境Mock LLM | P1 |
| 105 | TEST-010 | 测试数据生成器 | 生成测试用DDL和SQL | P2 |

---

## 模块九：部署与运维 (106-110)

| # | 任务ID | 任务名称 | 描述 | 优先级 |
|---|--------|----------|------|--------|
| 106 | OPS-001 | Docker配置 | 创建Dockerfile和docker-compose | P1 |
| 107 | OPS-002 | 健康检查 | Kubernetes readiness/liveness探针 | P2 |
| 108 | OPS-003 | 指标导出 | Prometheus指标端点 | P2 |
| 109 | OPS-004 | 配置热更新 | 无重启更新配置 | P2 |
| 110 | OPS-005 | 启动脚本 | entrypoint.sh编排脚本 | P2 |

---

## 任务依赖关系图

```
阶段1 (可并行)
├── INIT-* (项目初始化)
└── CFG-* (配置模块)
    ↓
阶段2 (可并行)
├── LLM-* (LLM集成)
├── RAG-* (RAG系统) 
├── SEC-* (安全模块)
└── FLT-* (过滤模块)
    ↓
阶段3 (可并行)
├── DB-* (数据库模块)
└── GEN-* (SQL生成)
    ↓
阶段4 (可并行)
├── API-* (API层)
└── TEST-* (测试)
    ↓
阶段5
└── OPS-* (部署)
```

---

## 优先级说明

| 优先级 | 说明 | 任务范围 |
|--------|------|-----------|
| P0 | 核心功能，必需 | INIT-*, LLM-001-005, RAG-001,005-011, GEN-001-004, DB-001-002,006-009, SEC-001-005, API-001-006, TEST-003 |
| P1 | 重要功能 | 其余未标注P0的任务 |
| P2 | 增强功能 | 标注为P2的任务 |

---

## 并行开发分组建议

### Agent 1: 配置与LLM集成
- INIT-001 到 INIT-005
- CFG-001 到 CFG-005
- LLM-001 到 LLM-014

### Agent 2: RAG与SQL生成
- RAG-001 到 RAG-015
- GEN-001 到 GEN-015

### Agent 3: 数据库与安全
- DB-001 到 DB-011
- SEC-001 到 SEC-010

### Agent 4: API与过滤
- FLT-001 到 FLT-010
- API-001 到 API-010

### Agent 5: 测试与部署
- TEST-001 到 TEST-010
- OPS-001 到 OPS-005
