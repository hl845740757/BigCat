# Proposal

## Why

Excel 导出原先用整数位置 ID 表示共享字符串，生成的配置字段无法直接表达这个用途。子表和基表的同名字段如果配置不同，导出过程也可能把一种类型的数据写给另一种类型的配置字段。

## What Changes

- **BREAKING** 字段标记为 `i18n` 或 `intern` 时，标量导出为 `SstString`，列表导出为 `List<SstString>`。生成的 C# 配置列表使用 `ImmutableList<SstString>`，通过 `SstString.Value` 读取文本。
- 在项目的 `SheetCfg.tt` 中声明共享字符串类型，由 Excel 代码生成器映射到已有的运行时结构体。Dson 继续使用整数位置 ID 表示共享字符串。
- 提供独立的继承字段校验器。导出流程在读取 Excel 后、生成共享字符串表前调用它，报告子表和基表的同名字段在类型或原始表头选项字符串上的差异。

## Capabilities

### New Capabilities

- `excel-export` 规定共享字符串字段的数据表示、生成类型以及继承字段的表头一致性。

### Modified Capabilities

## Impact

- C# 的 `Wjybxx.BigCatTool.Generator`、Excel 项目模板与 `Wjybxx.BigCatTool.Tests` 受影响。生成字段的消费者需要按新类型更新调用，并用同一轮导出生成 DS、Dson 和 C# 配置类。
- Unity 项目使用这些 C# 配置类时，需要重新生成配置并检查使用旧整型字段的调用方。运行时继续使用现有的 `SstString`、`SstStringCodec` 和 `SstMgr`。
- Java 框架和注解处理器的接口维持现有行为。此变更的生成和校验入口位于 C# Excel 工具。
