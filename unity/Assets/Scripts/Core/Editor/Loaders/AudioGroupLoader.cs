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
/// AudioGroup加载器
///
/// 支持路径引用和name引用：
/// 1.路径引用，形如"Assets/xxx/audio_group.asset"
/// 2.name引用，形如"audio_group_name"或"{audio_group_name}"
/// </summary>
public static class AudioGroupLoader
{
    private static readonly Dictionary<string, AudioGroup> _nameToAudioGroup = new(StringComparer.OrdinalIgnoreCase);
    private static double _lastSearchTime;

    public static AudioGroup LoadAudioGroup(string groupPath) {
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
            return AssetDatabase.LoadAssetAtPath<AudioGroup>(groupPath);
        }
        // name引用
        string assetName = groupPath;
        if (_nameToAudioGroup.TryGetValue(assetName, out AudioGroup audioGroup)) {
            if (audioGroup && assetName == audioGroup.name) {
                return audioGroup;
            }
            _nameToAudioGroup.Remove(assetName);
        }
        // 避免频繁检索资源
        if (Time.realtimeSinceStartup - _lastSearchTime < 1) {
            return null;
        }
        _lastSearchTime = Time.realtimeSinceStartup;
        foreach (string guid in AssetDatabase.FindAssets("t:AudioGroup", UnityEditorUtil.audioSearchFolders)) {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            audioGroup = AssetDatabase.LoadAssetAtPath<AudioGroup>(assetPath);
            if (!audioGroup) {
                continue;
            }
            string folderName = UnityEditorUtil.GetLastDirectoryName(assetPath);
            _nameToAudioGroup[audioGroup.name] = audioGroup;
            _nameToAudioGroup[$"{folderName}/{audioGroup.name}"] = audioGroup;
            //
            _nameToAudioGroup[$"{nameof(AudioGroup)}:{audioGroup.name}"] = audioGroup;
            _nameToAudioGroup[$"{nameof(AudioGroup)}:{folderName}/{audioGroup.name}"] = audioGroup;
        }
        _nameToAudioGroup.TryGetValue(assetName, out audioGroup);
        return audioGroup;
    }

    public static AudioClip LoadAudioClip(ObjectPath audioPath) {
        AudioGroup audioGroup = LoadAudioGroup(audioPath.collection);
        return audioGroup ? audioGroup.GetAudioClip(audioPath) : null;
    }
}
}
