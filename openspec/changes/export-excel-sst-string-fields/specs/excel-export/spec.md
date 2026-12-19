# Spec Delta

## Purpose

统一 Excel 配置导出中共享字符串字段的类型声明和数据表示，确保生成的 C# 配置可以通过位置 ID 读取文本，并在导出数据前发现继承字段的表头配置差异。

## ADDED Requirements

### Requirement: 共享字符串字段的导出表示

Excel 导出 SHALL 按本页签表头的 `i18n` 和 `intern` 选项处理共享字符串。任一选项为 `true` 时，`string` 字段的 DS 类型 SHALL 为 `SstString`，`List<string>` 字段的 DS 类型 SHALL 为 `List<SstString>`。Dson SHALL 以数值位置 ID 表示每个共享字符串。

#### Scenario: 导出本地化或池化的单值字符串

- **WHEN** 分别导出标记为 `i18n: true` 的说明字段和标记为 `intern: true` 的图标路径字段
- **THEN** 两个字段在 DS 中均声明为 `SstString`，Dson 中各自包含可从共享字符串表查找文本的位置 ID

#### Scenario: 导出单元格内或拆列配置的字符串列表

- **WHEN** 导出标记为 `i18n: true` 或 `intern: true` 的 `List<string>` 字段，值配置在单个单元格中或拆到多个元素列中
- **THEN** DS 字段声明为 `List<SstString>`，Dson 按列表顺序包含每个元素的位置 ID

### Requirement: 生成的配置字段使用运行时共享字符串类型

当项目模板以 `nonGenerate: true` 声明 `SstString` 时，Excel 代码生成 SHALL 使用已有的 `Wjybxx.BigCat.Fx.SstString`，并 SHALL 跳过模板结构体的 C# 输出。DS 中的 `List<SstString>` SHALL 生成 `ImmutableList<SstString>` 配置字段。

#### Scenario: 从项目模板和表格声明生成 C# 配置

- **WHEN** 项目模板包含带有 `nonGenerate: true` 的 `SstString` 声明，表格 DS 同时使用此类型和它的列表
- **THEN** 标量字段绑定到 `Wjybxx.BigCat.Fx.SstString`，`ImmutableList<SstString>` 的元素绑定到同一运行时类型
- **AND** Excel 代码生成跳过模板结构体对应的 `SstString.cs`

### Requirement: 继承字段的表头一致性校验

Excel 导出入口 SHALL 在读取工作簿后、转换共享字符串字段前对普通子类型表执行继承字段校验。子表与基表的同名字段 MUST 具有相同的表头类型和 `Header.options` 原始字符串。校验失败时 SHALL 报告字段名、两侧的表名和有差异的值，供调用方中止导出。

#### Scenario: 子表字段的类型和选项均存在差异

- **WHEN** 校验 `Item.Base` 与 `Item.Equip`，且两表同名字段的类型和选项字符串均不一致
- **THEN** 校验失败，错误给出字段名、基表和子表名称，同时报告类型和选项字符串差异

#### Scenario: 选项字符串的书写不同

- **WHEN** 子表与基表的同名字段类型一致，选项的含义相同但原始字符串存在顺序或空白差异
- **THEN** 校验失败，错误报告选项字符串差异

#### Scenario: 表头类型和选项字符串完全一致

- **WHEN** 子表与基表的同名字段类型和选项字符串完全一致
- **THEN** 该字段通过校验，后续按各页签表头执行共享字符串处理
