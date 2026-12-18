#region LICENSE

// Copyright 2025 wjybxx(845740757@qq.com)
// 
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// 
//     http://www.apache.org/licenses/LICENSE-2.0
// 
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

#endregion

using Wjybxx.BTree;
using Wjybxx.Dson.Codec.Attributes;
using Blackboard = Wjybxx.BigCat.Util.Blackboard;

namespace Wjybxx.BigCat.Editor.Assetor.Tasks
{
/// <summary>
/// 编辑器下直接将收集器到信息生成PackageInfo文件
/// </summary>
[DsonSerializable(NamespaceAliases = new string[]
{
    "BigCatUtil = Wjybxx.BigCat.Util",
})]
public class EditorBuildTask : LeafTask<Blackboard>
{
    /// <summary>
    /// 二进制格式输出路径
    /// </summary>
    public string binFilePath;
    /// <summary>
    /// 文本格式输出路径
    /// </summary>
    public string textFilePath;

    protected override void Execute() {
        BuildPackageInfo packageInfo = blackboard.Get(BuildKeys.packageInfo);
        string binFilePath = UnityEditorUtil.ConvertToFilePath(this.binFilePath);
        string textFilePath = UnityEditorUtil.ConvertToFilePath(this.textFilePath);
        BuildUtil.WriteManifest(packageInfo, binFilePath, textFilePath);
        SetSuccess();
    }

    protected override void OnEventImpl(object eventObj) {
    }
}
}