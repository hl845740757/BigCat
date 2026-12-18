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
using UnityEditor;
using UnityEngine;
using Wjybxx.BigCat.Core;
using Wjybxx.Commons;

namespace Wjybxx.BigCat.Editor.Loaders
{
/// <summary>
/// SpriteGroup加载器
///
/// 支持路径引用和name引用：
/// 1.路径引用，形如"Assets/xxx/sprite_group.asset"
/// 2.name引用，形如"sprite_group_name"或"{sprite_group_name}"
/// </summary>
public static class SpriteGroupLoader
{
    private static readonly Dictionary<string, SpriteGroup> _nameToSpriteGroup = new(StringComparer.OrdinalIgnoreCase);
    private static double _lastSearchTime;

    public static SpriteGroup LoadSpriteGroup(string groupPath) {
        if (string.IsNullOrWhiteSpace(groupPath)) {
            return null;
        }
        // 替换变量占位符 {sm_body8001} => sm_body8001
        int idx = groupPath.IndexOf('{');
        if (idx >= 0) {
            int endIdx = groupPath.LastIndexOf('}');
            if (endIdx < idx) {
                throw new Exception($"Invalid group path: {groupPath}");
            }
            groupPath = groupPath.Substring2(idx + 1, endIdx);
        }
        if (groupPath.LastIndexOf('/') > 0) {
            return AssetDatabase.LoadAssetAtPath<SpriteGroup>(groupPath);
        }
        // name引用
        string assetName = groupPath;
        if (_nameToSpriteGroup.TryGetValue(assetName, out SpriteGroup spriteGroup)) {
            if (spriteGroup && assetName == spriteGroup.name) {
                return spriteGroup;
            }
            _nameToSpriteGroup.Remove(assetName);
        }
        // 避免频繁检索资源
        if (Time.realtimeSinceStartup - _lastSearchTime < 1) {
            return null;
        }
        _lastSearchTime = Time.realtimeSinceStartup;
        foreach (string guid in AssetDatabase.FindAssets("t:SpriteGroup", UnityEditorUtil.spriteSearchFolders)) {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            spriteGroup = AssetDatabase.LoadAssetAtPath<SpriteGroup>(assetPath);
            if (!spriteGroup) {
                continue;
            }
            string folderName = UnityEditorUtil.GetLastDirectoryName(assetPath);
            _nameToSpriteGroup[spriteGroup.name] = spriteGroup;
            _nameToSpriteGroup[$"{folderName}/{spriteGroup.name}"] = spriteGroup;
            //
            _nameToSpriteGroup[$"{nameof(SpriteGroup)}:{spriteGroup.name}"] = spriteGroup;
            _nameToSpriteGroup[$"{nameof(SpriteGroup)}:{folderName}/{spriteGroup.name}"] = spriteGroup;
        }
        _nameToSpriteGroup.TryGetValue(assetName, out spriteGroup);
        return spriteGroup;
    }

    public static Sprite LoadSprite(ObjectPath spritePath) {
        if (spritePath.IsEmpty || spritePath.localId < 0) { // localId为索引
            return null;
        }
        SpriteGroup spriteGroup = LoadSpriteGroup(spritePath.collection);
        if (spriteGroup) {
            return spriteGroup.GetSprite(spritePath);
        }
        return null;
    }
}
}
