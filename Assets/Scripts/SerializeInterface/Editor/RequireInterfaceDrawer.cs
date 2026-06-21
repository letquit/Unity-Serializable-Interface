using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// 【RequireInterface 特性绘制器】
/// 
/// 核心职责：
/// 为标记了 [RequireInterface(typeof(IFoo))] 的普通 Unity 对象字段
/// 提供带接口校验的 Inspector UI
/// 
/// 与 InterfaceReferenceDrawer 的关键区别：
/// - InterfaceReferenceDrawer: 作用于 InterfaceReference<T> 包装类型
/// - RequireInterfaceDrawer:   作用于原始字段类型（MB/SO/Object）
/// 
/// 适用场景：
/// 当不需要运行期类型安全（getter/setter 校验），
/// 仅需编辑器期拖放校验时，此方案更简洁
/// </summary>
[CustomPropertyDrawer(typeof(RequireInterfaceAttribute))]
public class RequireInterfaceDrawer : PropertyDrawer
{
    /// <summary>
    /// 从 attribute 基类中提取具体的 RequireInterfaceAttribute 实例
    /// ⚠️ PropertyDrawer.attribute 由 Unity 自动注入，无需手动查找
    /// </summary>
    private RequireInterfaceAttribute RequireInterfaceAttribute => (RequireInterfaceAttribute)attribute;

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        Type requiredInterfaceType = RequireInterfaceAttribute.InterfaceType;
        
        EditorGUI.BeginProperty(position, label, property);

        // 🎯 分支处理：数组 vs 单值字段
        // SerializedProperty.isArray + Generic 是 Unity 识别序列化数组的标准方式
        if (property.isArray && property.propertyType == SerializedPropertyType.Generic)
        {
            DrawArrayField(position, property, label, requiredInterfaceType);
        }
        else
        {
            DrawInterfaceObjectField(position, property, label, requiredInterfaceType);
        }

        EditorGUI.EndProperty();

        // 复用 InterfaceReferenceUtil 绘制接口名称标签
        // 需要先从字段类型中解包出元素类型（处理数组/List 情况）
        var args = new InterfaceArgs(GetTypeOrElementType(fieldInfo.FieldType), requiredInterfaceType);
        InterfaceReferenceUtil.OnGUI(position, property, label, args);
    }

    /// <summary>
    /// 【自定义数组绘制】手动实现数组元素的逐行渲染
    /// 
    /// ⚠️ 为什么不用 EditorGUI.PropertyField 自动绘制数组？
    /// 因为默认的折叠式数组 UI 无法为每个元素注入接口校验逻辑。
    /// 这里选择了最简化的平铺展示，牺牲了折叠功能换取校验一致性。
    /// 
    /// 💡 生产级改进方向：
    /// - 使用 ReorderableList 获得拖拽排序、右键菜单等专业体验
    /// - 添加折叠/展开状态持久化
    /// - 支持分页显示大量元素
    /// </summary>
    private void DrawArrayField(Rect position, SerializedProperty property, GUIContent label, Type interfaceType)
    {
        // 绘制数组大小输入框
        property.arraySize = EditorGUI.IntField(
            new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight),
            label.text + " Size",
            property.arraySize
        );

        // 逐行绘制每个数组元素
        float yOffset = EditorGUIUtility.singleLineHeight;
        for (int i = 0; i < property.arraySize; i++)
        {
            var element = property.GetArrayElementAtIndex(i);
            var elementRect = new Rect(
                position.x,
                position.y + yOffset,
                position.width,
                EditorGUIUtility.singleLineHeight
            );
            
            DrawInterfaceObjectField(elementRect, element, new GUIContent($"Element {i}"), interfaceType);
            yOffset += EditorGUIUtility.singleLineHeight;
        }
    }

    /// <summary>
    /// 【核心绘制】带接口校验的对象选择框
    /// 
    /// 与 InterfaceReferenceDrawer.DrawInterfaceObjectField 的逻辑几乎相同，
    /// 但操作的是原始 SerializedProperty 而非 underlyingValue 子属性
    /// </summary>
    private void DrawInterfaceObjectField(
        Rect position, SerializedProperty property, GUIContent label, Type interfaceType)
    {
        var oldReference = property.objectReferenceValue;
        
        // 同样使用 typeof(Object) 作为宽泛类型，接口校验在下方手动完成
        var newReference = EditorGUI.ObjectField(position, label, oldReference, typeof(Object), true);

        if (newReference != null && newReference != oldReference)
        {
            // 仅在引用实际发生变化时才执行校验
            // 避免每帧 Repaint 都触发 GetComponent / IsAssignableFrom
            ValidateAndAssignObject(property, newReference, interfaceType);
        }
        else if (newReference == null)
        {
            // 用户主动清空引用
            property.objectReferenceValue = null;
        }
        // newReference == oldReference 时不做任何操作（保持原值）
    }

    /// <summary>
    /// 【统一校验点】验证对象是否实现目标接口并赋值
    /// 
    /// 校验优先级：
    /// 1. GameObject → 自动 GetComponent（用户体验优化）
    /// 2. 直接类型匹配 → IsAssignableFrom（覆盖 SO、Component 等）
    /// 3. 都不满足 → 警告 + 拒绝赋值
    /// </summary>
    private void ValidateAndAssignObject(SerializedProperty property, Object newReference, Type interfaceType)
    {
        // 路径 A：拖入的是 GameObject，尝试自动查找接口组件
        if (newReference is GameObject gameObject)
        {
            var component = gameObject.GetComponent(interfaceType);
            if (component != null)
            {
                property.objectReferenceValue = component;
                return;
            }
        }
        // 路径 B：拖入的是具体对象（Component/SO/其他 UObject）
        // IsAssignableFrom 覆盖了：
        //   - 直接实现接口的类
        //   - 通过基类间接实现接口的类
        //   - 接口本身的赋值（虽然罕见）
        else if (interfaceType.IsAssignableFrom(newReference.GetType()))
        {
            property.objectReferenceValue = newReference;
            return;
        }

        // ❌ 校验失败
        Debug.LogWarning($"The assigned object does not implement '{interfaceType.Name}'.");
        property.objectReferenceValue = null;
    }

    /// <summary>
    /// 【类型解包】从字段类型中提取实际的元素类型
    /// 
    /// 用途：为 InterfaceReferenceUtil 提供正确的 ObjectType
    /// 以便在接口标签旁显示正确的类型约束信息
    /// 
    /// 覆盖三种情况：
    /// - IDamageable[]       → IsArray → GetElementType()
    /// - List<IDamageable>   → IsGenericType → GetGenericArguments()[0]
    /// - IDamageable         → 直接返回
    /// </summary>
    private Type GetTypeOrElementType(Type type)
    {
        if (type.IsArray) return type.GetElementType();
        if (type.IsGenericType) return type.GetGenericArguments()[0];
        return type;
    }
}