---
name: datascript-syntax
description: 编写或检查 BigCat 的 DataScript（.ds）文件。涵盖声明、泛型、RPC、Dson 实例、文件选项，以及 C# 代码生成和 Unity 编辑器注解。
version: 1.1.0
disable-model-invocation: true
---

# DataScript（.ds）

DataScript 定义数据类型、RPC 服务和 Dson 实例。BigCat 用它生成 C# 代码，也用它给 Unity DataEditor 提供类型信息。

## 源码与样例

- 语法以 [DSFileParser.cs](../../../csharp/Wjybxx.BigCatTool.Core/src/DataScript/DSFileParser.cs)、[DSKeywords.cs](../../../csharp/Wjybxx.BigCatTool.Core/src/DataScript/DSKeywords.cs) 和 [Annotation.cs](../../../csharp/Wjybxx.BigCatTool.Core/src/Core/Annotation.cs) 为准。
- 类型、导入、实例和别名的解析见 [DSRepository.cs](../../../csharp/Wjybxx.BigCatTool.Core/src/DataScript/DSRepository.cs)。代码生成选项见 [DSAnnotations.cs](../../../csharp/Wjybxx.BigCatTool.Core/src/DataScript/DSAnnotations.cs) 和 [CodeGeneratorHelper.cs](../../../csharp/Wjybxx.BigCatTool.Core/src/DataScript/CodeGeneratorHelper.cs)，编辑器选项见 [VariableCfg.cs](../../../unity/Assets/Scripts/Core/Editor/DataScript/VariableCfg.cs)。
- 参考 [Unity 的 test.ds](../../../unity/Assets/Editor/DataScripts/test.ds)、[common.ds](../../../unity/Assets/Editor/DataScripts/common.ds) 和 [NUnit 样例 data_script.ds](../../../csharp/Wjybxx.BigCatTool.Tests/res/data_script.ds)。需要验证解析、依赖解析或代码生成时，运行 `dotnet test csharp/Wjybxx.BigCatTool.Tests/Wjybxx.BigCatTool.Tests.csproj --filter FullyQualifiedName~DSCompilerTest`。

## 文件选项与导入

```ds
import "other.ds";
import public "common.ds";

inst @file {
  macro_types: [region, endregion],
  csharp_namespace: "Example.Generated",
  java_package: "cn.example",
  data_class: true,
  codec_alias_prefix: "${fileName}",
}
```

- 文件选项写在 `inst @file` 的 Dson 对象中，键值写成 `key: value`。旧的顶层 `option key = value;` 会被忽略。
- 普通 `import` 引入文件，`import public` 会向上游使用方传递依赖。DS 类型的命名空间取文件简单名，例如 `common.Vector3`；嵌套类型可用 `Outer.Inner`。`csharp_namespace` 和 `java_package` 是文件选项，与 DS 的类型查找作用域分开。
- 交给 C# 生成器处理的文件需要 `csharp_namespace`。`data_class` 设置文件内 class 和 struct 的相等性生成默认值。`codec_alias_prefix` 只影响默认别名，`"${fileName}"` 取文件简单名，显式 `alias` 原样使用。

## 声明、字段和 RPC

```ds
class Item {
    readonly int32 id = 1;
    fxp64 price = 2;
    RefId owner = 3;
    int32? discount = 4;
    Map<int32, List<string>> tags = 5;
}

class SpecialItem : Item {
    string label = 1;
}

struct Point {
    readonly float x = 1;
    readonly float y = 2;
}

enum ExampleCode {
    None = 0;
    Mask = 0x10;
    Loopback =127.0.0.1;
}

service ItemService {
    func Echo(Item item) : (Item) = 1;
    func Reset() : () = 2;
}
```

- 解析器按行处理声明。类型头以 `{` 收尾，成员各占一行，`}` 单独一行。class 支持继承，struct 和 enum 不声明基类。class、struct 和 service 内可嵌套 class、struct 或 enum，service 在顶层声明。
- 字段、方法和枚举项用 `= 编号;` 结尾。字段和方法各自的编号在声明容器内唯一。继承层次中的字段编号可以重复，查找字段用名字。字段支持 `readonly`，字段可见性修饰符 `public`、`private` 会报错。
- 字段和方法编号用十进制。枚举值还支持十六进制和四段点分整数。点分值紧贴 `=` 和 `;`，如 `Loopback =127.0.0.1;`。每段为字节，按高位到低位拼接，首段最多为 127。
- `func` 的请求和返回各有一对括号。请求最多一个参数，参数名可省略，空括号表示无参数或无返回。泛型请求类型不带参数名时，内部避免空格，例如 `Map<int32,string>`。
- 泛型支持嵌套、继承和 `where` 约束。约束关键字为 `struct`、`class`、`new`，可用逗号组合，例如 `where U: class, new`。可空值类型可写成 `int32?` 或 `Nullable<int32>`。

### 内置类型

- 原子类型为 `int32`、`int64`、`float`、`double`、`bool`、`string`、`bytes`、`fxp64`。`fxp64` 是 64 位万分比定点数。
- 内建结构为 `DateTime`、`Timestamp`、`RefId`、`Pair<K,V>`。旧稿中的 `ObjectPtr` 类型迁移到 `RefId`，其字段为 `collection`、`localPath`、`localId`、`type`。
- 容器和装箱类型包括 `List<T>`、`HashSet<T>`、`Map<K,V>`、`Object`、`Nullable<T>`。内置类型位于 `global`。

## Dson 实例

```ds
inst baseDefaults { count: 1, label: "default" }
inst extraDefaults { count: 2 }
inst Item/Preview from baseDefaults, extraDefaults {
    label: "preview"
}

inst previewItems [
    { count: 1, label: "first" },
    { count: 2, label: "second" }
]
```

- `inst` 放在顶层，值为 Dson 对象或数组。带嵌套对象或数组的实例，将嵌套内容放在开括号之后的下一行。简单的对象或数组可写在同一行。
- 对象实例可通过 `from` 依次合并多个模板。后面的模板覆盖前面同名顶层键，实例自己的值最后覆盖。数组实例直接赋值。实例和类型分开索引，可以同名；Unity 样例也使用 `Vector3/1` 形式的实例名。

## 注解与编辑器

- 注解使用 `// @Type{...}` 或 `// @Type[...]`，内容是单行 Dson。旧稿中的裸写法 `// @Type` 会被当作普通注释；空注解写成 `// @Type{}`。名称以英文字母开头，可包含字母、数字、下划线和点。
- 注解可以紧贴声明的上一行，也可以写在声明的行尾。空白行会清除待绑定的注释，行尾说明文字可写在 `@Type{...}` 前面。通过 `macro_types` 声明的宏使用独立注释行，归属文件级。用于编辑器分组时可写 `// @region[Inventory]` 与 `// @endregion{}`，并在它们之前配置 `inst @file`。
- `@Namespace{cs: "UnityEngine"}` 可为外部类型指定命名空间。外部类型镜像常与 `@Options{nonGenerate: true}` 配合，参见 `common.ds`。
- 类型的 `@Options` 常见键包括 `isFlags`、`isIndexes`、`baseType`、`dataClass`、`nonGenerate`、`alias`、`style`、`projection`。`isFlags` 表示枚举值是掩码，`isIndexes` 表示枚举值可作下标。`projection` 指定目标类型，生成器跳过投影声明本身。`elementNames: "xyzw"` 为 `Double4`、`Long4`、`Fxp4` 投影提供分量名。
- 字段的 `@Options` 常见键包括 `nonSerialized`、`nonEqual`、`encodeFeatures`、`decodeFeatures`。`nonSerialized` 跳过序列化，`nonEqual` 同时跳过相等性比较和哈希计算。`ssti: true` 标记 `int32` 或 `List<int32>` 保存共享字符串索引。序列化特征可写成数组 `[NumberHex, NumberFixed]` 或用 `|` 分隔的字符串，特征名忽略大小写。生成器也识别字段上的 `@NonSerialized{}` 和 `@SerializeReference{}`。

### Unity 编辑器常用选项

- `@Editor{}` 负责显示、输入和布局。常用键有 `displayType`、`displayName`、`tooltip`、`min`、`max`、`initNull`、`isDelayed`、`isMultiline`、`isInteger`、`isFolder`、`isSheet`、`pathType`、`minWidth`、`maxWidth`、`maxHeight`、`labels`（字符串数组）、`labelMargin` 和 `labelMargins`（允许空元素的数组）。`dsonType` 选择导出的内建结构，如 `Double4`、`Long4` 或 `RefId`，`nodeFeatures` 配置节点能力。
- `@PortField{side: Right, distinct: true, expanded: true}` 配置端口。方向包括 `Left`、`Right`、`Bottom`，默认 `Right`。`distinct` 约束集合或 Map 的端口连接去重，`expanded` 指定默认展开，同侧只配一个默认展开端口。集合或 Map 的元素作为端口时，也要标注容器字段。`@PortNameRemap{"a.b.c": "显示名"}` 用于静态字段路径。
- `@PopField{value: 1, displayName: AABB}` 配置下拉项，重复注解会合并。整数下拉项可用 `@PopField{@{EColor}}` 从枚举加载。`@BranchField{ctrl: type, value: 1, displayName: radius}` 用整数或字符串控制值选择字段分支。
- `@PloyField[Vector2, Vector3]` 配置多态候选，集合或 Map 时作用于元素。`@MaskField[Left, Right]` 配置掩码名，`@MaskField[@{EColor}]` 可从 `isIndexes` 枚举取名。`@Candidates[Vector2, Vector3]` 用于字符串字段候选。
