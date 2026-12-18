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
using UnityEngine;
using Wjybxx.Commons.Collections;

namespace Wjybxx.BigCat.UI
{
/// <summary>
/// 桌面抽象(更像手机的分屏)
///
/// PS：桌面是一个简单的窗口容器，职责很轻。
/// </summary>
public sealed class Desktop
{
    /// <summary>
    /// 桌面id
    /// </summary>
    private readonly int _desktopId;
    /// <summary>
    /// 根画布
    /// </summary>
    private readonly Canvas _canvas;
    /// <summary>
    /// 当前桌面的窗口
    /// </summary>
    private readonly List<Window> _stack = new(4);

    /// <summary>
    /// 未被上方窗口覆盖的暴露区域(互不相交的矩形集合)
    /// </summary>
    private List<Rect> _exposedRegion = new(16);
    /// <summary>
    /// 区域扣除时的临时缓冲，与<see cref="_exposedRegion"/>交换复用
    /// </summary>
    private List<Rect> _tempRegion = new(16);
    /// <summary>
    /// 世界包围盒计算的角点缓存
    /// </summary>
    private readonly Vector3[] _corners = new Vector3[4];

    /// <summary>
    /// 窗口开启序号
    /// (用于实现新打开的窗口在更上层)
    /// (会动态修正，避免无限膨胀)
    /// </summary>
    private int openOrder;
    /// <summary>
    /// 桌面是否处于显示状态
    /// </summary>
    private bool showing;

    internal Desktop(int desktopId, Canvas canvas) {
        _desktopId = desktopId;
        _canvas = canvas;
    }

    /// <summary>
    /// 桌面id
    /// </summary>
    public int DesktopId => _desktopId;
    /// <summary>
    /// 当前是否处于显示状态
    /// </summary>
    public bool IsShowing => showing;
    /// <summary>
    /// 当前栈信息
    /// </summary>
    public List<Window> Stack => _stack;
    /// <summary>
    /// 顶部Window
    /// </summary>
    public Window TopWindow => _stack.TryPeekLast(out Window window) ? window : null;
    /// <summary>
    /// 底部Window
    /// </summary>
    public Window BottomWindow => _stack.TryPeekFirst(out Window window) ? window : null;

    #region stack

    /// <summary>
    /// 展示桌面
    /// </summary>
    internal void Show() {
        showing = true;
        SortWindows(); // 会setActive
        foreach (Window window in _stack) {
            window.Repaint();
        }
    }

    /// <summary>
    /// 隐藏桌面
    ///
    /// 注意：桌面被隐藏，不意味着窗口逻辑被暂停。
    /// </summary>
    internal void Hide() {
        showing = false;
        foreach (Window window in _stack) {
            window.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 添加窗口
    /// </summary>
    internal void Add(Window window, bool refresh = true) {
        if (window.desktop != null) throw new ArgumentException("Window.desktop != null");
        window.desktop = this;
        window.openOrder = ++openOrder;
        _stack.Add(window);
        if (!showing) {
            window.gameObject.SetActive(false);
        }
        if (refresh) {
            SortWindows();
        }
    }

    /// <summary>
    /// 删除窗口
    /// </summary>
    internal void Remove(Window window, bool refresh = true) {
        if (window.desktop != this) throw new ArgumentException("window.desktop != this");
        _stack.Remove(window);
        window.desktop = null;
        if (refresh) {
            SortWindows();
        }
    }

    /// <summary>
    /// 删除窗口
    /// </summary>
    internal void RemoveAt(int index, bool refresh = true) {
        Window window = _stack[index];
        _stack.RemoveAt(index);
        window.desktop = null;
        if (refresh) {
            SortWindows();
        }
    }

    /// <summary>
    /// 将创建移动到顶部
    /// (允许用户调用；通常用户点击某个窗口的时候，就需要将Window移动到顶层)
    /// </summary>
    public void MoveToTop(Window window) {
        if (window.desktop != this) throw new ArgumentException("window.desktop != this");
        if (TopWindow == window) {
            return;
        }
        _stack.Remove(window);
        _stack.Add(window);
        SortWindows();
    }

    /// <summary>
    /// 将窗口移动到底部
    /// (允许用户调用)
    /// </summary>
    public void MoveToBottom(Window window) {
        if (window.desktop != this) throw new ArgumentException("window.desktop != this");
        if (BottomWindow == window) {
            return;
        }
        _stack.Remove(window);
        _stack.Insert(0, window);
        SortWindows();
    }

    /// <summary>
    /// 重排序Window层级
    /// TODO PC游戏的话，窗口是可以挪动的，需要动态处理Window的Active状态；暂改为public，允许用户随时调用。
    /// </summary>
    public void SortWindows() {
        // 非显示状态下不纠正窗口层级，Show的时候会修正
        if (!showing) {
            return;
        }
        openOrder = 0;
        foreach (Window window in _stack) {
            window.openOrder = ++openOrder;
        }
        _stack.Sort(WindowComparer.Inst);
        for (int index = _stack.Count - 1; index >= 0; index--) {
            _stack[index].transform.SetSiblingIndex(index);
        }
        UpdateActiveState();
        // 修正Window的画布层级 -- 需要为每个Window画布预留一段层级，才能确保上面界面的Node一定显示在最上面
        const int sortOrderPerWindow = WindowCfg.MAX_SORT_ORDER + 1;
        for (int index = 0; index < _stack.Count; index++) {
            Window window = _stack[index];
            window.SetCanvasLayer(_canvas.sortingLayerID, _canvas.sortingOrder + (index * sortOrderPerWindow));
        }
    }

    /// <summary>
    /// 自顶向下维护"未被上方窗口覆盖的暴露区域"：
    /// 窗口可见 ⇔ 其矩形与暴露区域存在交集，被上方窗口组合完全覆盖的窗口隐藏。
    /// </summary>
    private void UpdateActiveState() {
        _exposedRegion.Clear();
        // 以画布为初始区域，顺带剔除完全在屏幕外的窗口
        _exposedRegion.Add(GetWorldAABB((RectTransform)_canvas.transform));
        for (int i = _stack.Count - 1; i >= 0; i--) {
            Window window = _stack[i]; // 暂不处理最小化和最大化逻辑
            Rect rect = GetWorldAABB(window.transform);
            bool visible = RegionOverlaps(_exposedRegion, rect);
            window.gameObject.SetActive(visible);
            if (visible) {
                SubtractRect(rect); // 已隐藏的窗口不遮挡下方：其矩形必包含于上方窗口的并集，扣除是空操作
            }
        }
    }

    /// <summary>
    /// 暴露区域与矩形的严格相交测试
    /// 注：贴边(零面积交集)不算相交，因此不能使用Rect.Overlaps。
    /// </summary>
    private static bool RegionOverlaps(List<Rect> region, Rect rect) {
        for (int index = 0; index < region.Count; index++) {
            Rect piece = region[index];
            if (piece.xMin < rect.xMax && rect.xMin < piece.xMax
                                       && piece.yMin < rect.yMax && rect.yMin < piece.yMax) {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 从暴露区域中扣除矩形
    ///
    /// 注：
    /// 1.结果保持互不相交，每个相交片段最多拆分为4条带。
    /// 2.不考虑旋转，矩形以世界空间AABB参与运算。
    /// </summary>
    private void SubtractRect(Rect rect) {
        List<Rect> temp = _tempRegion;
        List<Rect> region = _exposedRegion;
        temp.Clear();
        for (int index = 0; index < region.Count; index++) {
            Rect piece = region[index];
            if (piece.xMin >= rect.xMax || rect.xMin >= piece.xMax
                                        || piece.yMin >= rect.yMax || rect.yMin >= piece.yMax) {
                temp.Add(piece); // 不相交，原样保留
                continue;
            }
            float xMin = Mathf.Max(piece.xMin, rect.xMin);
            float xMax = Mathf.Min(piece.xMax, rect.xMax);
            float yMin = Mathf.Max(piece.yMin, rect.yMin);
            float yMax = Mathf.Min(piece.yMax, rect.yMax);
            // 左、右、下、上四条带，天然互不相交
            if (piece.xMin < xMin) temp.Add(Rect.MinMaxRect(piece.xMin, piece.yMin, xMin, piece.yMax));
            if (xMax < piece.xMax) temp.Add(Rect.MinMaxRect(xMax, piece.yMin, piece.xMax, piece.yMax));
            if (piece.yMin < yMin) temp.Add(Rect.MinMaxRect(xMin, piece.yMin, xMax, yMin));
            if (yMax < piece.yMax) temp.Add(Rect.MinMaxRect(xMin, yMax, xMax, piece.yMax));
        }
        (_exposedRegion, _tempRegion) = (_tempRegion, _exposedRegion); // 交换复用，避免分配
    }

    /// <summary>
    /// 获取变换的世界空间AABB
    ///
    /// 注：
    /// 1.所有窗口都是Canvas的直接子节点，世界空间坐标可直接比较。
    /// 2.transform.rect不含窗口在屏幕上的位置，不能直接用于相交测试。
    /// </summary>
    private Rect GetWorldAABB(RectTransform rt) {
        rt.GetWorldCorners(_corners);
        Vector3 min = _corners[0];
        Vector3 max = _corners[0];
        for (int i = 1; i < 4; i++) {
            min = Vector3.Min(min, _corners[i]);
            max = Vector3.Max(max, _corners[i]);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private class WindowComparer : IComparer<Window>
    {
        internal static WindowComparer Inst { get; } = new WindowComparer();

        public int Compare(Window lhs, Window rhs) {
            if (lhs == null || rhs == null) {
                return lhs == null ? -1 : 1;
            }
            int r = lhs.windowCfg.sortLayer.CompareTo(rhs.windowCfg.sortLayer);
            if (r != 0) return r;
            r = lhs.windowCfg.sortOrder.CompareTo(rhs.windowCfg.sortOrder);
            if (r != 0) return r;
            return lhs.openOrder.CompareTo(rhs.openOrder);
        }
    }

    #endregion
}
}