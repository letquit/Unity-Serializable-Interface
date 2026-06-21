using UnityEditor;
using UnityEngine;

/// <summary>
/// 【InterfaceReference 编辑器 UI 工具类】
/// 
/// 核心职责：在 ObjectField 右侧叠加绘制接口名称标签
/// 
/// 视觉效果：
/// - 未赋值时：显示 "(IDamageable)" 提示期望类型
/// - 已赋值且鼠标悬停时：显示 "(IDamageable)" 方便快速确认
/// - 已赋值且未悬停时：显示 "*" 作为紧凑的"已配置"标记
/// 
/// 设计哲学：
/// 与 InterfaceReferenceDrawer 分离，遵循单一职责原则。
/// Drawer 负责数据绑定与校验，Util 负责纯视觉装饰。
/// 这种拆分使得样式调整不会影响核心序列化逻辑。
/// </summary>
public class InterfaceReferenceUtil
{
    /// <summary>
    /// 缓存的标签样式
    /// ⚠️ 必须为 static：GUIStyle 创建开销较大，且 OnGUI 每帧调用
    /// 延迟初始化而非静态构造函数：避免在不需要时触发 EditorStyles 访问
    /// </summary>
    private static GUIStyle labelStyle;

    /// <summary>
    /// 绘制接口名称标签的主入口
    /// 由 InterfaceReferenceDrawer.OnGUI 在 EditorGUI.EndProperty() 之后调用
    /// </summary>
    /// <param name="position">ObjectField 的完整矩形区域</param>
    /// <param name="property">底层序列化属性（用于判断是否已赋值）</param>
    /// <param name="label">字段标签（本方法未使用，保留以匹配调用签名）</param>
    /// <param name="args">包含接口类型信息的参数容器</param>
    public static void OnGUI(Rect position, SerializedProperty property, GUIContent label, InterfaceArgs args)
    {
        InitializeStyleIfNeeded();

        // 获取当前控件 ID 并减 1，对齐到前一个控件（即 ObjectField）
        // ⚠️ 这是一个脆弱的约定：依赖 Unity 内部控件 ID 分配顺序
        // 如果 Unity 版本更新改变了 ID 分配策略，此处可能失效
        var controlID = GUIUtility.GetControlID(FocusType.Passive) - 1;

        // 检测鼠标是否悬停在字段区域上
        var isHovering = position.Contains(Event.current.mousePosition);

        // 🎯 三态显示逻辑：
        // null → 显示接口名（引导用户拖入正确类型）
        // 非null + hover → 显示接口名（快速确认契约类型）
        // 非null + !hover → 显示 "*"（节省空间，减少视觉噪音）
        var displayString = property.objectReferenceValue == null || isHovering
            ? $"({args.InterfaceType.Name})"
            : "*";

        DrawInterfaceNameLabel(position, displayString, controlID);
    }

    /// <summary>
    /// 在 ObjectField 右侧精确绘制接口名称标签
    /// 
    /// ⚠️ 仅在 Repaint 事件中绘制：
    /// IMGUI 是多遍渲染系统，Layout/Repaint/Paint 等事件类型中
    /// 只有 Repaint 才应执行实际绘制操作，否则会导致重复绘制或布局错乱
    /// </summary>
    private static void DrawInterfaceNameLabel(Rect position, string displayString, int controlID)
    {
        if (Event.current.type != EventType.Repaint) return;

        // 微调常量：补偿 ObjectField 内部 padding 和边框
        const int additionalLeftWidth = 3;   // 左侧额外宽度，防止文字裁切
        const int verticalIndent = 1;       // 垂直内缩，使标签居中于字段高度

        var context = EditorGUIUtility.TrTextContent(displayString);
        var size = labelStyle.CalcSize(context);

        // 计算标签的最终绘制位置：右对齐于 ObjectField 内部
        var labelPos = position;
        labelPos.width = size.x + additionalLeftWidth;
        labelPos.x += position.width - labelPos.width - 18;  // 18px = ObjectField 右侧按钮预留区
        labelPos.height -= verticalIndent * 2;
        labelPos.y += verticalIndent;

        // 使用 GUIStyle.Draw 而非 GUI.Label：
        // ✅ 支持 controlID 参数，可正确响应拖放高亮状态
        // ✅ 与 Unity 内置控件的视觉行为保持一致
        labelStyle.Draw(
            labelPos,
            EditorGUIUtility.TrTextContent(displayString),
            controlID,
            DragAndDrop.activeControlID == controlID,  // 拖放经过时高亮
            false                                       // 非键盘焦点
        );
    }

    /// <summary>
    /// 延迟初始化标签样式
    /// 
    /// 样式继承自 EditorStyles.objectField 以确保：
    /// - 字体、字号、字重与 ObjectField 内文本完全一致
    /// - 跟随 Unity 主题切换（Dark/Light/Personal）自动适配
    /// 
    /// 覆盖的属性：
    /// - alignment: 右对齐（标签贴靠字段右边缘）
    /// - padding: 右侧 2px 内边距（防止文字紧贴边框）
    /// </summary>
    private static void InitializeStyleIfNeeded()
    {
        if (labelStyle != null) return;

        labelStyle = new GUIStyle(EditorStyles.label)
        {
            font = EditorStyles.objectField.font,
            fontSize = EditorStyles.objectField.fontSize,
            fontStyle = EditorStyles.objectField.fontStyle,
            alignment = TextAnchor.MiddleRight,
            padding = new RectOffset(0, 2, 0, 0),
        };
    }
}