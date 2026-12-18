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

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Wjybxx.Commons;

namespace Wjybxx.BigCat.Util
{
/// <summary>
/// 基础的的黑板实现
/// </summary>
public class Blackboard
{
#nullable disable
    private Blackboard shared; // 共享内存区
    private readonly Dictionary<DataKey, UnionValue> dataMap;
#nullable restore
    public Blackboard(int capacity = 0) {
        dataMap = new Dictionary<DataKey, UnionValue>(capacity);
    }

    /// <summary>
    /// 可通过指定比较器实现引用相等，提高查询效率
    /// </summary>
    /// <param name="comparer">key比较器</param>
    /// <param name="capacity">初始空间</param>
    public Blackboard(IEqualityComparer<DataKey> comparer, int capacity = 0) {
        dataMap = new Dictionary<DataKey, UnionValue>(capacity, comparer);
    }

    /// <summary>
    /// 绑定的共享内存
    /// </summary>
    public Blackboard Shared {
        get => shared;
        set => shared = value;
    }

    /// <summary>
    /// 清理数据
    /// </summary>
    public void Clear() {
        dataMap.Clear();
    }

    /// <summary>
    /// 重置对象（会清理共享黑板引用）
    /// </summary>
    public virtual void Reset() {
        shared = null;
        dataMap.Clear();
    }

    /// <summary>
    /// 字段数量
    /// (本地字段数，与clear对应)
    /// </summary>
    public int Count => dataMap.Count;

    /// <summary>
    /// 是否包含目标字段
    /// </summary>
    /// <param name="key">数据键</param>
    /// <param name="localOnly">是否仅查询本地黑板</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ContainsKey(DataKey key, bool localOnly = false) {
        return dataMap.ContainsKey(key) || (!localOnly && shared != null && shared.ContainsKey(key));
    }

    /// <summary>
    /// 将本地变量导出到共享内存
    /// </summary>
    /// <param name="key"></param>
    /// <returns></returns>
    public bool ExportToShared(DataKey key) {
        if (shared != null && dataMap.Remove(key, out UnionValue value)) {
            shared.dataMap[key] = value;
            return true;
        }
        return false;
    }

    /// <summary>
    /// 合并目标所有Key
    /// (通常用于拷贝上下文)
    /// </summary>
    public void PutAll(Blackboard source, bool recursion = false) {
        foreach (var pair in source.dataMap) {
            dataMap[pair.Key] = pair.Value;
        }
        if (!recursion) return;
        while ((source = source.Shared) != null) {
            foreach (var pair in source.dataMap) {
                dataMap[pair.Key] = pair.Value;
            }
        }
    }

    #region 泛型key

    /// <summary>
    /// 设置字段值(优先设置到本地)
    /// </summary>
    /// <param name="key">数据键</param>
    /// <param name="value">字段值</param>
    /// <param name="localOnly">是否仅写入本地黑板(不写入共享黑板)</param>
    public void Set<T>(DataKey<T> key, T value, bool localOnly = false) {
        if (localOnly || shared == null || dataMap.ContainsKey(key) || !shared.ContainsKey(key)) {
            // 避免值类型测试null产生装箱
            UnionValue unionValue = (typeof(T).IsValueType || value != null) ? key.Box(value) : UnionValue.Null;
            dataMap[key] = unionValue;
            // CollectionsMarshal.GetValueRefOrAddDefault(dataMap, key, out _) = unionValue;
        } else {
            shared.Set(key, value);
        }
    }

    /// <summary>
    /// 获取字段值
    /// </summary>
    /// <param name="key">数据键</param>
    /// <param name="localOnly">是否仅查询本地黑板</param>
    public T Get<T>(DataKey<T> key, bool localOnly = false) {
        if (dataMap.TryGetValue(key, out UnionValue unionValue)) {
            return unionValue.IsNull ? default : key.Unbox(in unionValue);
        }
        if (!localOnly && shared != null) {
            return shared.Get(key);
        }
        return default;
    }

    /// <summary>
    /// 获取字段值
    /// </summary>
    public bool TryGet<T>(DataKey<T> key, out T value, bool localOnly = false) {
        if (dataMap.TryGetValue(key, out UnionValue unionValue)) {
            value = unionValue.IsNull ? default : key.Unbox(in unionValue);
            return true;
        }
        if (!localOnly && shared != null) {
            return shared.TryGet(key, out value);
        }
        value = default;
        return false;
    }

    /// <summary>
    /// 移除字段
    /// </summary>
    /// <param name="key">数据键</param>
    /// <param name="localOnly">是否仅移除本地黑板的数据</param>
    /// <returns>是否存在并移除成功</returns>
    public bool Remove<T>(DataKey<T> key, bool localOnly = false) {
        if (dataMap.Remove(key)) {
            return true;
        }
        if (!localOnly && shared != null) {
            return shared.Remove(key);
        }
        return false;
    }

    public bool Remove<T>(DataKey<T> key, out T value, bool localOnly = false) {
        if (dataMap.Remove(key, out UnionValue unionValue)) {
            value = unionValue.IsNull ? default : key.Unbox(in unionValue);
            return true;
        }
        if (!localOnly && shared != null) {
            return shared.Remove(key, out value);
        }
        value = default;
        return false;
    }

    #endregion

    #region nullable支持

    public void Set<T>(DataKey<T?> key, T? value, bool localOnly = false) where T : struct {
        if (localOnly || shared == null
                      || dataMap.ContainsKey(key) || !shared.ContainsKey(key)) {
            UnionValue unionValue = value.HasValue ? key.Box(value.Value) : UnionValue.Null;
            dataMap[key] = unionValue;
        } else {
            shared.Set(key, value);
        }
    }

    public T? Get<T>(DataKey<T?> key, bool localOnly = false) where T : struct {
        if (dataMap.TryGetValue(key, out UnionValue unionValue)) {
            return unionValue.IsNull ? null : key.Unbox(in unionValue);
        }
        if (!localOnly && shared != null) {
            return shared.Get(key);
        }
        return null;
    }

    public bool TryGet<T>(DataKey<T?> key, out T? value, bool localOnly = false) where T : struct {
        if (dataMap.TryGetValue(key, out UnionValue unionValue)) {
            value = unionValue.IsNull ? null : key.Unbox(in unionValue);
            return true;
        }
        if (!localOnly && shared != null) {
            return shared.TryGet(key, out value);
        }
        value = null;
        return false;
    }

    public bool Remove<T>(DataKey<T?> key, bool localOnly = false) where T : struct {
        if (dataMap.Remove(key)) {
            return true;
        }
        if (!localOnly && shared != null) {
            return shared.Remove(key);
        }
        return false;
    }

    public bool Remove<T>(DataKey<T?> key, out T? value, bool localOnly = false) where T : struct {
        if (dataMap.Remove(key, out UnionValue unionValue)) {
            value = unionValue.IsNull ? null : key.Unbox(in unionValue);
            return true;
        }
        if (!localOnly && shared != null) {
            return shared.Remove(key, out value);
        }
        value = null;
        return false;
    }

    #endregion
}
}