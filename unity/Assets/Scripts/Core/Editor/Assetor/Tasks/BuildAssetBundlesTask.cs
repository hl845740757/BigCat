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

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Wjybxx.BigCat.Assetor;
using Wjybxx.BTree;
using Wjybxx.Commons;
using Wjybxx.Dson.Codec.Attributes;
using Blackboard = Wjybxx.BigCat.Util.Blackboard;

namespace Wjybxx.BigCat.Editor.Assetor.Tasks
{
/// <summary>
/// 构建AssetBundle文件，并补齐文件信息
///
/// 注：
/// 1.该任务只处理<see cref="EBundleType.AssetBundle"/>，原始文件Bundle由单独的任务生成。
/// 2.构建目标与压缩方式由<see cref="BuildPipelineTask"/>提供。
/// 3.构建完成后会补齐fileSize/fileCRC/fileHash/unityCRC，供清单和下载校验使用。
/// </summary>
[DsonSerializable(NamespaceAliases = new string[]
{
    "BigCatUtil = Wjybxx.BigCat.Util",
})]
public class BuildAssetBundlesTask : LeafTask<Blackboard>
{
    /// <summary>
    /// Bundle输出目录（相对于工程根目录或绝对路径）
    /// </summary>
    public string outputPath;
    /// <summary>
    /// 构建前是否清空输出目录
    /// </summary>
    public bool cleanOutput;
    /// <summary>
    /// 是否在输出目录生成清单
    /// </summary>
    public bool writeManifest = true;

    protected override void Execute() {
        if (string.IsNullOrEmpty(outputPath)) {
            throw new ArgumentException("outputPath is empty");
        }
        BuildPackageInfo packageInfo = blackboard.Get(BuildKeys.packageInfo);
        if (packageInfo == null) {
            throw new InvalidOperationException("packageInfo is missing");
        }
        BuildPipelineTask pipeline = GetFirstAncestorOfType<BuildPipelineTask>()!;
        BuildTarget buildTarget = pipeline.buildTarget;
        ECompression compression = pipeline.compression;
        string fullOutputPath = Path.GetFullPath(UnityEditorUtil.ConvertToFilePath(outputPath));
        if (cleanOutput && Directory.Exists(fullOutputPath)) {
            Directory.Delete(fullOutputPath, true);
        }
        Directory.CreateDirectory(fullOutputPath);
        //
        List<AssetBundleBuild> builds = packageInfo.GetPipelineBuilds();
        if (builds.Count == 0) {
            if (writeManifest) {
                WriteManifestToOutput(packageInfo, fullOutputPath);
            }
            SetSuccess();
            return;
        }
        AssetBundleManifest manifest;
        try {
            manifest = BuildPipeline.BuildAssetBundles(fullOutputPath, builds.ToArray(),
                ToBuildOptions(compression), buildTarget);
        }
        catch (Exception ex) {
            Debug.LogException(ex);
            SetFailed((int)BuildErrorCodec.BundleBuildFailed);
            return;
        }
        if (manifest == null) {
            SetFailed((int)BuildErrorCodec.BundleBuildFailed);
            return;
        }
        // Unity可能因为资产无效而跳过部分Bundle，这里进行校验
        HashSet<string> builtBundleNames = new HashSet<string>(manifest.GetAllAssetBundles());
        foreach (AssetBundleBuild build in builds) {
            if (!builtBundleNames.Contains(build.assetBundleName)) {
                throw new Exception($"AssetBundle not built: {build.assetBundleName}");
            }
        }
        // 补齐Bundle文件信息
        int rawFileBundleCount = 0;
        foreach (BuildBundleInfo bundleInfo in packageInfo.id2BundleDic.Values) {
            if (bundleInfo.assetList.Count == 0 || bundleInfo.provided) {
                continue;
            }
            if (bundleInfo.bundleType != EBundleType.AssetBundle) {
                rawFileBundleCount++;
                continue;
            }
            string filePath = Path.Combine(fullOutputPath, bundleInfo.bundleName);
            if (!File.Exists(filePath)) {
                throw new FileNotFoundException($"AssetBundle file not found: {filePath}");
            }
            ComputeFileInfo(filePath, bundleInfo);
        }
        if (rawFileBundleCount > 0) {
            Debug.LogWarning($"BuildAssetBundlesTask skipped {rawFileBundleCount} RawFileBundle(s), "
                             + "they must be built by another task.");
        }
        if (writeManifest) {
            WriteManifestToOutput(packageInfo, fullOutputPath);
        }
        Debug.Log($"Build asset bundles success, count: {builds.Count}, output: {fullOutputPath}");
        SetSuccess();
    }

    private static void WriteManifestToOutput(BuildPackageInfo packageInfo, string outputPath) {
        BuildUtil.WriteManifest(packageInfo,
            Path.Combine(outputPath, "manifest.bin"),
            Path.Combine(outputPath, "manifest.dson"));
    }

    private static BuildAssetBundleOptions ToBuildOptions(ECompression compression) {
        return compression switch
        {
            ECompression.None => BuildAssetBundleOptions.UncompressedAssetBundle,
            ECompression.LZMA => BuildAssetBundleOptions.None,
            ECompression.LZ4 => BuildAssetBundleOptions.ChunkBasedCompression,
            _ => throw new AssertionError(compression.ToString())
        };
    }
    
    /// <summary>
    /// 计算Bundle文件的尺寸、CRC32、SHA1和Unity CRC
    /// </summary>
    private static void ComputeFileInfo(string filePath, BuildBundleInfo bundleInfo) {
        FileInfo fileInfo = new FileInfo(filePath);
        if (fileInfo.Length > int.MaxValue) {
            throw new Exception($"AssetBundle is too large: {filePath}");
        }
        bundleInfo.fileSize = (int)fileInfo.Length;
        bundleInfo.fileCRC = BuildUtil.ComputeCrc32(filePath);
        bundleInfo.fileHash = BuildUtil.ComputeSHA1(filePath);
        bundleInfo.unityCRC = BuildUtil.ReadUnityCRC(filePath + ".manifest");
    }

    protected override void OnEventImpl(object eventObj) {
    }
}
}