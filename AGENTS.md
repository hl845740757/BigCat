# BigCat 项目指引

## 项目结构

- [`csharp/`](csharp/README.md) 是主要实现，包含运行时框架、开发工具、代码生成器和 NUnit 测试。独立 .NET 解决方案为 `csharp/BigCat.sln`。
- [`java/`](java/README.md) 保留核心框架的 Java 实现。`java/apts/` 是独立构建的注解处理器，`java/framework/` 是 Maven 多模块工程。
- `unity/` 是 Unity 工程，包含客户端和编辑器代码。编辑器版本以 [`ProjectVersion.txt`](unity/ProjectSettings/ProjectVersion.txt) 为准。

## 开发约定

- 保持运行时、开发工具和编辑器的依赖边界。运行时代码不得依赖编辑器程序集，通用 C# 模块尽量避免依赖 Unity。
- 调查或修改相关机制时，查阅 [RPC 设计](docs/Rpc.md)、[Protobuf 规范](docs/Protobuf.md) 或[文件加载流程](docs/FileReload.md)。涉及共享接口时，检查 C#、Java 和 Unity 中受影响的调用方。
- 项目技能统一放在 [`.agents/skills/`](.agents/skills/)。
- 在新增代码或修改代码行为前，读取并遵循 [code-assum](.agents/skills/code-assum/SKILL.md) 技能，检查并按需记录代码依赖和有意偏离约束的权衡。
- 在新增代码或修改代码行为前，读取并遵循 [code-scope](.agents/skills/code-scope/SKILL.md) 技能，按工程可达范围判断防御性代码是否必要。

## 构建与验证

- C# 从仓库根目录运行 `dotnet test csharp/BigCat.sln`，也可对受影响的测试项目单独运行 `dotnet test`。遇到 Commons 包还原问题时，参照 [C# 构建说明](csharp/README.md) 配置本地 NuGet 源。
- Java 使用 JDK 21。从仓库根目录运行 `mvn -f java/apts/pom.xml clean install` 安装注解处理器，再运行 `mvn -f java/framework/pom.xml test` 验证框架。
- Unity 相关变更使用 `unity/` 工程和对应版本的 Unity Editor 验证。

## OpenSpec

- 正式规范在 `openspec/specs/`，变更在 `openspec/changes/`。通过 `pnpm exec openspec list` 查看当前变更。
- 为新需求起草变更时使用 `openspec-propose` 技能。撰写提案、设计、规范和任务时遵循 [OpenSpec 配置](openspec/config.yaml)。
