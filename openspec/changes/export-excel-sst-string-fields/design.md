# Design

## Context

`SstGenerator` 在内存表上就地写入位置 ID。`DataScriptGenerator` 随后从表头生成 DS，Excel 的 Dson 和 C# 生成器共用构建后的 DS 仓库。数据与代码的序列化版本计算均使用 DS 字段的类型符号和名称。[提案](proposal.md) · [Excel 导出流程](../../../docs/ExcelExport.md)

## Goals / Non-Goals

**Goals**

- 将共享字符串字段的类型映射限定在 Excel 代码生成器，并复用运行时已有的结构体和编解码器。
- 在 SST 修改表头之前比较子表与基表的原始声明，让错误指向应当修正的 Excel 配置。

**Non-Goals**

- Dson 表级记录布局和常量类型范围由各自的导出流程定义。

## Decisions

### 项目模板声明类型，Excel 生成器绑定运行时结构体

`SheetCfg.tt` 声明 `SstString`，DS 仓库可据此解析标量和列表。Excel 专用 `ClassGenerator` 将类型映射到 `Wjybxx.BigCat.Fx.SstString`，列表沿用已有的不可变集合规则。全局 DS 类型或通用 `CodeGeneratorHelper` 映射会让 Excel 特有的约定扩散到其他 DS 生成场景。Excel 工具通过 C# 类型名生成引用，运行时源码继续通过现有 `SstStringCodec` 和 `SstMgr` 读取。

模板用 `nonGenerate: true` 将声明标记为运行时类型的镜像。生成器需识别该标记并跳过独立输出，避免项目命名空间内的同名结构体遮蔽运行时类型。[能力规范](specs/excel-export/spec.md)

### 保持位置 ID 表示

共享字符串表沿用现有的位置分配和文本去重。内存表在 SST 阶段更新字段类型和单元格值，Dson 按数值位置 ID 写入单值和列表。将完整字符串或结构体对象写进 Dson 会改变共享表的职责并影响现有运行时读取路径。

### 在原始表头上独立校验继承关系

调用方在读取工作簿后执行 `SheetInheritanceValidator`，基表查找沿用 DS 生成的命名规则。校验器直接比较同名逻辑字段的类型和 `Header.options` 原始字符串，汇总差异。客户端和服务端标记、注解顺序及空白都参与字符串比较。独立校验保留各页签原始配置，随后 SST 按各页签的本地表头运行。

## Risks / Trade-offs

- [生成同名结构体] → `SheetReaderTest.Test` 在独立输出目录核对配置字段的类型和运行时命名空间引用，并断言该目录没有生成 `SstString.cs`。[任务清单](tasks.md)
- [配置与数据的版本错配] → 字段类型符号参与序列化版本计算。使用同一次导出生成的 DS、Dson 和 C# 配置类部署。
- [旧工作簿的继承表头配置不一致] → 校验报告基表和子表的差异。样例工作簿已补齐 `Item.Equip.desc` 的 `i18n` 标记。
- [常量配置引用共享字符串列] → `ConstGenerator` 当前会拒绝 `SstString` 值列。迁移时检查原先将共享字符串位置 ID 用作常量的配置。

## Migration Plan

1. 在项目使用的 `SheetCfg.tt` 声明 `SstString`，按校验结果对齐子表与基表表头。
2. 从 Excel 重新生成 `.ds`、Dson 和 C# 配置类，同时使用该轮生成的共享字符串文件。C# 与 Unity 调用方通过 `SstString.Value` 读取文本。
3. 回滚时成组恢复旧版模板、生成器、配置类、Dson 和共享字符串文件。
