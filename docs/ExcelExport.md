# Excel 导出流程

仓库中的端到端示例从读取 `test.xlsx` 开始，依次执行继承字段校验、共享字符串处理、DataScript 生成、Dson 导出、常量生成和 C# 配置类生成。
- [表格设计](表格设计.md)

```mermaid
flowchart LR
    Excel["Excel 工作簿"] --> Read["ExcelUtil 读取到 SheetRepository"]
    Read --> Validate["SheetInheritanceValidator 校验继承字段"]
    Validate --> SST["SstGenerator 处理共享字符串，可能改变字段类型"]
    SST --> DS["DataScriptGenerator 生成 .ds"]
    DS --> Repo["DSRepository.Build()"]
    Repo --> Dson["DsonGenerator 导出表数据"]
    SST --> Dson
    Repo --> Class["Excel ClassGenerator 生成 C# 配置类"]
    SST -.-> Const["ConstGenerator 按配置导出常量"]
```

## 导出步骤

1. **读取 Excel。** `ExcelUtil` 将有效页签读入 `SheetRepository`。普通表按列定义字段，参数表按行定义字段。[ExcelUtil](../csharp/Wjybxx.BigCatTool.Generator/src/Excel/ExcelUtil.cs)
2. **校验继承字段。** 读表后调用 `SheetInheritanceValidator.Execute()`，直接比较子类型表和基表同名字段的类型及 `Header.options` 原始字符串。选项中的书写顺序和空白也必须一致。发现差异时，异常会列出字段和两侧的表头配置。[SheetInheritanceValidator](../csharp/Wjybxx.BigCatTool.Generator/src/Excel/SheetInheritanceValidator.cs)
3. **生成共享字符串表。** `SstGenerator` 按各页签自己的表头选项处理字段，为字符串位置分配 ID，并将相同文本写入同一个共享条目。它用位置 ID 替换单元格值，更新内存表的字段类型。[SstGenerator](../csharp/Wjybxx.BigCatTool.Generator/src/Excel/SSTGenerator.cs)
4. **生成并解析 DataScript。** `DataScriptGenerator` 将表格声明追加到模板，并按 `RequireMode` 选择客户端字段、服务端字段或两者的并集。`outPath` 以 `.ds` 结尾时输出单个文件，否则按表组生成多个文件。将这些文件加入 `DSRepository` 后调用 `Build()`，解析字段类型及继承关系。[DataScriptGenerator](../csharp/Wjybxx.BigCatTool.Generator/src/Excel/DataScriptGenerator.cs)
5. **导出 Dson 数据。** `DsonGenerator` 按 DS 声明顺序输出字段。普通表的每条记录是一个数组，参数表输出对象。默认生成 `.dson2` 二进制文件，可通过 `enableText` 同时输出 `.dson` 文本。[DsonGenerator](../csharp/Wjybxx.BigCatTool.Generator/src/Excel/DsonGenerator.cs)
6. **生成 C#。** Excel 的 `ClassGenerator` 根据同一份 DS 仓库生成配置类，并将表格集合映射为不可变集合。`ConstGenerator` 可根据配置从表格额外生成常量类。[ClassGenerator](../csharp/Wjybxx.BigCatTool.Generator/src/Excel/ClassGenerator.cs) · [ConstGenerator](../csharp/Wjybxx.BigCatTool.Generator/src/Excel/ConstGenerator.cs)

## `i18n` 和 `intern` 字段

`i18n: true` 表示字段文本需要本地化翻译，`intern: true` 表示字段文本需要池化。两种选项在导出阶段共用同一套共享字符串表示。

| Excel 类型 | 生成的 DataScript 类型 | 生成的 C# 类型 | Dson 值 |
| --- | --- | --- | --- |
| `string` | `SstString` | `SstString` | `locationId` |
| `List<string>` | `List<SstString>` | `ImmutableList<SstString>` | `locationId` 列表 |

`SstString` 是项目 DataScript 类型，由模板声明。Excel 的 `ClassGenerator` 将它映射到已有的 `Wjybxx.BigCat.Fx.SstString`，并根据 `nonGenerate` 跳过模板结构体本身的 C# 生成。[SheetCfg.tt](../csharp/Wjybxx.BigCatTool.Tests/res/SheetCfg.tt)

```text
//@Options{nonGenerate: true}
struct SstString {
    readonly int32 locationId = 1;
}
```

## 共享字符串文件与运行时读取

| 文件 | 内容 |
| --- | --- |
| `location.db` | 导表时用来复用位置 ID 的单元格坐标映射 |
| `lsst.index` | 运行时从 `locationId` 到共享字符串 ID（`ssti`）的索引 |
| `sst.db` | 按 `ssti` 保存去重后的文本 |

Dson 通过 `SstStringCodec` 把位置 ID 读成 `SstString`。`SstMgr` 加载 `lsst.index` 和 `sst.db` 后，访问 `SstString.Value` 即可得到该位置对应的文本。[BuiltinCodecs](../csharp/Wjybxx.BigCat.Core/src/Util/BuiltinCodecs.cs) · [SstString](../csharp/Wjybxx.BigCat.Core/src/Fx/SstString.cs) · [SstMgr](../csharp/Wjybxx.BigCat.Core/src/Fx/SstMgr.cs)
