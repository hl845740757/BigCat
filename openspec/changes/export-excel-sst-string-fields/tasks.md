# Tasks

## 1. Shared String Export

- [x] 1.1 更新 Excel 的 SST 和 DS 导出类型。在 `SheetReaderTest.Test` 检查 `i18n` 和 `intern` 单值生成 `SstString`，单元格内列表和拆列列表都生成 `List<SstString>`。
- [x] 1.2 更新 Excel Dson 导出对共享字符串类型的处理。在 `SheetReaderTest.Test` 从二进制表读出两种列表，使用 `SstStringCodec` 和 SST 验证位置 ID 还原的文本及顺序。

## 2. Generated Configuration Types

- [x] 2.1 在项目 `SheetCfg.tt` 声明 `SstString`，在 Excel `ClassGenerator` 加入运行时类型映射。导出样例后核对配置源码引用 `Wjybxx.BigCat.Fx`，且字段是 `SstString` 和 `ImmutableList<SstString>`。
- [x] 2.2 使模板的 `nonGenerate: true` 在 Excel C# 生成中生效。在 `SheetReaderTest` 增加干净输出目录的回归检查，确认生成的配置绑定到运行时结构体且生成器跳过独立的 `SstString.cs`，然后重新运行整个测试类。

## 3. Inherited Field Validation

- [x] 3.1 在 `SheetInheritanceValidator` 直接比较继承字段的 `Header.options` 原始字符串，复用 DS 生成时的基表定位规则。在 `SheetReaderTest.ValidateInheritedFields` 验证分区子表的相同选项字符串通过，顺序或空白不同时报错，类型和选项字符串的差异会同时报告。
- [x] 3.2 将校验接在导出示例读表后、SST 生成前。补齐 `test.xlsx` 中 `Item.Equip.desc` 的 `i18n` 标记，更新导出流程文档，并通过 `SheetReaderTest.Test` 验证子表文本能够通过位置 ID 读取。

## Verification Record

2026-12-19 使用本机 Commons 源码在临时副本中运行 .NET 8 下的 `SheetReaderTest`。新增的回归断言先复现了旧生成器写出 `SstString.cs` 的行为，应用 `nonGenerate` 检查后整个测试类 4 项通过。

原始选项字符串的回归用例在旧校验下失败，改用字符串比较后 `.NET 8` 下的 `SheetReaderTest` 4 项通过。
