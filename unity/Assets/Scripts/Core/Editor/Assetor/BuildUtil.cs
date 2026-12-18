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
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using Wjybxx.BigCat.Assetor;
using Wjybxx.BigCat.Util;
using Wjybxx.Commons;
using Wjybxx.Commons.Pool;
using Wjybxx.Dson;
using Wjybxx.Dson.IO;
using Wjybxx.Dson.Text;

namespace Wjybxx.BigCat.Editor.Assetor
{
internal static class BuildUtil
{
    public static bool IsEditorAsset(string assetPath) {
        Type assetType = AssetDatabase.GetMainAssetTypeAtPath(assetPath);
        if (string.IsNullOrEmpty(assetType.Namespace)) {
            return true;
        }
        // 通常为文件夹和代码等 DefaultAsset
        return assetType.Namespace == "UnityEditor"
               || assetType.Namespace.StartsWith("UnityEditor.");
    }

    /// <summary>
    /// 将Package信息序列化为运行时和文本清单
    /// </summary>
    /// <param name="packageInfo">构建信息</param>
    /// <param name="binFilePath">二进制清单路径，为空则跳过</param>
    /// <param name="textFilePath">文本清单路径，为空则跳过</param>
    public static void WriteManifest(BuildPackageInfo packageInfo, string binFilePath, string textFilePath) {
        if (packageInfo == null) throw new ArgumentNullException(nameof(packageInfo));
        AssetPackageInfo manifest = packageInfo.Build();
        if (!string.IsNullOrEmpty(binFilePath)) {
            EnsureParentDirectory(binFilePath);
            if (File.Exists(binFilePath)) {
                File.Delete(binFilePath);
            }
            using DsonOutputs.ArrayOutput output = DsonOutputs.NewInstance(IArrayPool<byte>.Shared, 64 * 1024, 1024 * 1024);
            using DsonBinaryWriter<int> writer = new DsonBinaryWriter<int>(DsonWriterSettings.Default, output, false);
            manifest.Serialize(writer);
            //
            byte[] data = ArrayUtil.CopyOf(output.Buffer, 0, output.Position);
            File.WriteAllBytes(binFilePath, data);
        }
        if (!string.IsNullOrEmpty(textFilePath)) {
            EnsureParentDirectory(textFilePath);
            if (File.Exists(textFilePath)) {
                File.Delete(textFilePath);
            }
            DsonWriterSettings writerSettings = new DsonTextWriterSettings.Builder() { SoftLineLength = 150 }.Build();

            using StreamWriter streamWriter = new StreamWriter(File.Create(textFilePath), UnityEditorUtil.UTF8);
            using DsonTextWriter textWriter = new DsonTextWriter(writerSettings as DsonTextWriterSettings, streamWriter);
            manifest.Serialize(textWriter);
        }
    }

    private static void EnsureParentDirectory(string filePath) {
        string directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory)) {
            Directory.CreateDirectory(directory);
        }
    }

    private static readonly uint[] crc32Table = CreateCrc32Table();

    private static uint[] CreateCrc32Table() {
        const uint polynomial = 0xEDB88320;
        uint[] table = new uint[256];
        for (int index = 0; index < table.Length; index++) {
            uint crc = (uint)index;
            for (int bit = 0; bit < 8; bit++) {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ polynomial : crc >> 1;
            }
            table[index] = crc;
        }
        return table;
    }

    /// <summary>
    /// 计算文件的CRC32
    /// </summary>
    public static uint ComputeCrc32(string filePath) {
        uint crc = uint.MaxValue;
        byte[] buffer = ArrayPool<byte>.Shared.Rent(64 * 1024);
        try {
            using FileStream stream = File.OpenRead(filePath);
            int count;
            while ((count = stream.Read(buffer, 0, buffer.Length)) > 0) {
                for (int index = 0; index < count; index++) {
                    crc = (crc >> 8) ^ crc32Table[(int)((crc ^ buffer[index]) & 0xFF)];
                }
            }
        }
        finally {
            ArrayPool<byte>.Shared.Return(buffer);
        }
        return crc ^ uint.MaxValue;
    }

    /// <summary>
    /// 计算文件的SHA1
    /// </summary>
    public static string ComputeSHA1(string filePath) {
        using FileStream stream = File.OpenRead(filePath);
        using SHA1 sha1 = SHA1.Create();
        byte[] hash = sha1.ComputeHash(stream);
        StringBuilder sb = new StringBuilder(hash.Length * 2);
        foreach (byte b in hash) {
            sb.Append(b.ToString("x2"));
        }
        return sb.ToString();
    }

    /// <summary>
    /// 读取Unity生成的Bundle Manifest中的CRC
    /// </summary>
    public static uint ReadUnityCRC(string manifestFilePath) {
        if (!File.Exists(manifestFilePath)) {
            throw new FileNotFoundException($"AssetBundle manifest not found: {manifestFilePath}");
        }
        foreach (string line in File.ReadLines(manifestFilePath)) {
            string trimmedLine = line.TrimStart();
            if (!trimmedLine.StartsWith("CRC:", StringComparison.Ordinal)) {
                continue;
            }
            string value = trimmedLine.Substring(4).Trim();
            if (uint.TryParse(value, out uint crc)) {
                return crc;
            }
            break;
        }
        throw new InvalidDataException($"Unity CRC not found in manifest: {manifestFilePath}");
    }
}

/// <summary>
/// 黑板键
/// </summary>
internal static class BuildKeys
{
    /// <summary>
    /// 当前构建的包裹信息
    /// </summary>
    public static readonly DataKey<BuildPackageInfo> packageInfo
        = DataKeys.NewObjectKey<BuildPackageInfo>("packageInfo");
    /// <summary>
    /// 所有的资产路径缓存(含编辑器)
    /// </summary>
    public static readonly DataKey<IReadOnlyList<string>> allAssetPaths
        = DataKeys.NewObjectKey<IReadOnlyList<string>>("allAssetPaths");
    /// <summary>
    /// 规格化的资产路径缓存
    /// </summary>
    public static readonly DataKey<PathCache> pathCache
        = DataKeys.NewObjectKey<PathCache>("pathCache");
    /// <summary>
    /// 依赖缓存
    /// </summary>
    public static readonly DataKey<DependencyCache> dependencyCache
        = DataKeys.NewObjectKey<DependencyCache>("dependencyCache");
    /// <summary>
    /// 索引错误信息
    /// 注：用于外部统一收集日志
    /// </summary>
    public static readonly DataKey<string> indexReportLog
        = DataKeys.NewStringKey("indexReportLog");
}
}