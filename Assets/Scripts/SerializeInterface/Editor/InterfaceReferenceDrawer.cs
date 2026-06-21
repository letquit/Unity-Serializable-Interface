using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// 【自定义属性绘制器】为 InterfaceReference 提供 Inspector UI
/// 
/// 核心职责：
/// 1. 将隐藏的 underlyingValue 字段渲染为 ObjectField
/// 2. 在拖放/选择对象时验证其是否实现了目标接口
/// 3. 自动处理 GameObject → Component 的转换（拖入 GO 时自动查找组件）
/// 4. 支持单泛型和双泛型两种 InterfaceReference 变体
/// 5. 兼容数组/List 中的元素绘制
/// </summary>
[CustomPropertyDrawer(typeof(InterfaceReference<>))]   // 匹配 InterfaceReference<T>
[CustomPropertyDrawer(typeof(InterfaceReference<,>))]  // 匹配 InterfaceReference<T, U>
public class InterfaceReferenceDrawer : PropertyDrawer
{
    /// <summary>
    /// 必须与 InterfaceReference 类中的私有字段名完全一致
    /// ⚠️ 如果重构了字段名但忘记同步此处，Drawer 将静默失败
    /// </summary>
    private const string UnderlyingValueFieldName = "underlyingValue";

    /// <summary>
    /// Inspector 绘制入口
    /// </summary>
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        // 1. 获取被隐藏的实际序列化字段
        var underlyingProperty = property.FindPropertyRelative(UnderlyingValueFieldName);
        
        // 2. 通过反射从字段声明中提取泛型参数（接口类型 + 对象类型约束）
        var args = GetArguments(fieldInfo);

        // 3. 开始属性绘制（支持 Prefab Override、右键菜单等 Unity 标准行为）
        EditorGUI.BeginProperty(position, label, property);
        
        // 4. 绘制标准的对象选择框
        // ⚠️ 注意：这里传入 typeof(UnityEngine.Object) 而非 args.ObjectType
        // 原因：ObjectField 的类型过滤只支持 UnityEngine.Object 子类，
        // 无法直接按接口过滤。接口校验在下方手动完成。
        var assignedObject = EditorGUI.ObjectField(
            position, label, 
            underlyingProperty.objectReferenceValue,
            typeof(UnityEngine.Object),  // 允许选择所有 Unity 对象
            true                         // 允许场景内对象
        );

        // 5. 校验并赋值逻辑
        if (assignedObject != null)
        {
            if (assignedObject is GameObject gameObject)
            {
                // 🎯 关键体验优化：拖入 GameObject 时自动 GetComponent
                // 用户无需手动展开 GO 再拖具体组件，大幅降低操作摩擦
                ValidateAndAssignObject(
                    underlyingProperty,
                    gameObject.GetComponent(args.InterfaceType),  // 自动查找接口实现
                    gameObject.name,
                    args.InterfaceType.Name
                );
            }
            else
            {
                // 非 GameObject（如 ScriptableObject、Texture 等）直接校验
                ValidateAndAssignObject(
                    underlyingProperty,
                    assignedObject,
                    args.InterfaceType.Name
                );
            }
        }
        else
        {
            // 用户清空了引用
            underlyingProperty.objectReferenceValue = null;
        }

        EditorGUI.EndProperty();
        
        // 6. 可选：绘制额外的辅助 UI（如接口名称标签、警告图标等）
        // InterfaceReferenceUtil 是外部扩展工具类，不在当前文件中定义
        InterfaceReferenceUtil.OnGUI(position, underlyingProperty, label, args);
    }

    /// <summary>
    /// 【反射解析】从字段信息中提取 InterfaceReference 的泛型参数
    /// 
    /// 复杂度来源：需要处理四种情况
    /// ① InterfaceReference<IFoo>           → 单泛型，需回溯 BaseType
    /// ② InterfaceReference<IFoo, MB>       → 双泛型，直接提取
    /// ③ List<InterfaceReference<IFoo>>     → 列表元素，需先解包 IList<>
    /// ④ InterfaceReference<IFoo>[]         → 数组元素，Unity 对数组元素的
    ///                                        fieldInfo 已自动解包，等同①②
    /// </summary>
    private static InterfaceArgs GetArguments(FieldInfo fieldInfo)
    {
        Type objectType = null, interfaceType = null;
        Type fieldType = fieldInfo.FieldType;

        // 尝试直接从类型或其基类中提取泛型参数
        bool TryGetTypesFromInterfaceReference(Type type, out Type objType, out Type intfType)
        {
            objType = intfType = null;
            if (type?.IsGenericType != true) return false;

            var genericType = type.GetGenericTypeDefinition();
            
            // 单泛型版本继承自双泛型版本，需向上回溯一层
            if (genericType == typeof(InterfaceReference<>))
                type = type.BaseType;

            if (type?.GetGenericTypeDefinition() == typeof(InterfaceReference<,>))
            {
                var types = type.GetGenericArguments();
                intfType = types[0];  // TInterface
                objType = types[1];   // TObject
                return true;
            }

            return false;
        }

        // 当字段类型本身不是 InterfaceReference 时，尝试从 IList<> 元素类型中提取
        // 覆盖 List<InterfaceReference<...>> 的情况
        void GetTypesFromList(Type type, out Type objType, out Type intfType)
        {
            objType = intfType = null;
            var listInterface = type.GetInterfaces()
                .FirstOrDefault(x =>
                    x.IsGenericType &&
                    x.GetGenericTypeDefinition() == typeof(IList<>));

            if (listInterface != null)
            {
                var elementType = listInterface.GetGenericArguments()[0];
                TryGetTypesFromInterfaceReference(elementType, out objType, out intfType);
            }
        }

        // 优先直接提取，失败则尝试从 List 中提取
        if (!TryGetTypesFromInterfaceReference(fieldType, out objectType, out interfaceType))
        {
            GetTypesFromList(fieldType, out objectType, out interfaceType);
        }

        return new InterfaceArgs(objectType, interfaceType);
    }

    /// <summary>
    /// 【校验与赋值】统一的类型安全检查点
    /// 
    /// 设计意图：将所有"赋值是否合法"的判断集中在一处，
    /// 避免 OnGUI 中出现散落的条件分支
    /// </summary>
    /// <param name="property">序列化属性</param>
    /// <param name="targetObject">待赋值的对象（可能为 null）</param>
    /// <param name="componentNameOrType">用于错误消息的名称/类型字符串</param>
    /// <param name="interfaceName">非 null 时表示来自 GameObject.GetComponent 路径</param>
    private static void ValidateAndAssignObject(
        SerializedProperty property,
        Object targetObject,
        string componentNameOrType,
        string interfaceName = null)
    {
        if (targetObject != null)
        {
            // ✅ 校验通过：对象存在且实现了目标接口
            property.objectReferenceValue = targetObject;
        }
        else
        {
            // ❌ 校验失败：给出明确的上下文相关警告
            var message = interfaceName != null
                ? $"GameObject '{componentNameOrType}'"   // "GameObject 'Enemy' does not have..."
                : "assigned object";                       // "assigned object does not have..."

            Debug.LogWarning(
                $"The {message} does not have a component that implements '{componentNameOrType}'.");
            
            // 拒绝赋值，保持原值或清空
            property.objectReferenceValue = null;
        }
    }
}

/// <summary>
/// 【参数容器】封装 InterfaceReference 的两个泛型参数
/// 
/// 使用 struct 而非 class：
/// - 每次 OnGUI 都会调用 GetArguments，struct 避免堆分配
/// - 值语义天然适合这种纯数据载体
/// </summary>
public struct InterfaceArgs
{
    /// <summary>TObject：序列化对象的 Unity 基类约束</summary>
    public readonly Type ObjectType;
    
    /// <summary>TInterface：期望实现的接口类型</summary>
    public readonly Type InterfaceType;

    public InterfaceArgs(Type objectType, Type interfaceType)
    {
        // 防御性断言：确保泛型参数符合 InterfaceReference 的 where 约束
        // ⚠️ Assert 仅在 Editor 生效，不影响构建性能
        Debug.Assert(
            typeof(Object).IsAssignableFrom(objectType),
            $"{nameof(objectType)} needs to be of Type {typeof(Object)}.");
        
        Debug.Assert(
            interfaceType.IsInterface,
            $"{nameof(interfaceType)} needs to be an interface.");

        ObjectType = objectType;
        InterfaceType = interfaceType;
    }
}