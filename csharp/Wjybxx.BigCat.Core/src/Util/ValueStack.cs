#region LICENSE

// Copyright 2026 wjybxx(845740757@qq.com)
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

namespace Wjybxx.BigCat.Util
{
/// <summary>
/// 小型栈结构
/// </summary>
/// <typeparam name="T"></typeparam>
public struct ValueStack<T> where T : class
{
    public const int Capacity = 4;

    private T e0;
    private T e1;
    private T e2;
    private T e3;

    public bool IsEmpty => e0 == null && e1 == null && e2 == null && e3 == null;

    public int Count {
        get {
            if (e3 != null) return 4;
            if (e2 != null) return 3;
            if (e1 != null) return 2;
            if (e0 != null) return 1;
            return 0;
        }
    }

    public void Push(T item) {
        if (item == null) {
            throw new ArgumentNullException(nameof(item));
        }
        if (e0 == null) {
            e0 = item;
            return;
        }
        if (e1 == null) {
            e1 = item;
            return;
        }
        if (e2 == null) {
            e2 = item;
            return;
        }
        if (e3 == null) {
            e3 = item;
            return;
        }
        throw new InvalidOperationException("Stack is full");
    }

    public T Pop() {
        T item;
        if ((item = e3) != null) {
            e3 = null;
            return item;
        }
        if ((item = e2) != null) {
            e2 = null;
            return item;
        }
        if ((item = e1) != null) {
            e1 = null;
            return item;
        }
        if ((item = e0) != null) {
            e0 = null;
            return item;
        }
        throw new InvalidOperationException("Stack is empty");
    }

    public bool TryPop(out T item) {
        if ((item = e3) != null) {
            e3 = null;
            return true;
        }
        if ((item = e2) != null) {
            e2 = null;
            return true;
        }
        if ((item = e1) != null) {
            e1 = null;
            return true;
        }
        if ((item = e0) != null) {
            e0 = null;
            return true;
        }
        item = null;
        return false;
    }

    public bool TryPeek(out T item) {
        if ((item = e3) != null) {
            return true;
        }
        if ((item = e2) != null) {
            return true;
        }
        if ((item = e1) != null) {
            return true;
        }
        if ((item = e0) != null) {
            return true;
        }
        item = null;
        return false;
    }

    /// <summary>
    /// 移除指定元素(Equals)
    /// 注：默认从栈顶开始匹配。
    /// </summary>
    public bool Remove(T item) {
        if (item == null) {
            return false;
        }
        EqualityComparer<T> comparer = EqualityComparer<T>.Default;
        if (comparer.Equals(item, e3)) {
            e3 = null;
            return true;
        }
        if (comparer.Equals(item, e2)) {
            e2 = e3;
            e3 = null;
            return true;
        }
        if (comparer.Equals(item, e1)) {
            e1 = e2;
            e2 = e3;
            e3 = null;
            return true;
        }
        if (comparer.Equals(item, e0)) {
            e0 = e1;
            e1 = e2;
            e2 = e3;
            e3 = null;
            return true;
        }
        return false;
    }

    /// <summary>
    /// 移除指定元素(引用相等)
    /// 注：默认从栈顶开始匹配。
    /// </summary>
    public bool RemoveRef(object item) {
        if (item == null) {
            return false;
        }
        if (ReferenceEquals(item, e3)) {
            e3 = null;
            return true;
        }
        if (ReferenceEquals(item, e2)) {
            e2 = e3;
            e3 = null;
            return true;
        }
        if (ReferenceEquals(item, e1)) {
            e1 = e2;
            e2 = e3;
            e3 = null;
            return true;
        }
        if (ReferenceEquals(item, e0)) {
            e0 = e1;
            e1 = e2;
            e2 = e3;
            e3 = null;
            return true;
        }
        return false;
    }

    public void Clear() {
        e0 = null;
        e1 = null;
        e2 = null;
        e3 = null;
    }
}
}