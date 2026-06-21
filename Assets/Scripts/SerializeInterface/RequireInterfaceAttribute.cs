using System;
using UnityEngine;

/// <summary>
/// 【自定义特性】标记一个序列化字段需要绑定特定接口的实现
/// 
/// 核心作用：
/// Unity 原生不支持直接序列化接口类型。此 Attribute 作为"元数据桥梁"，
/// 将接口类型信息传递给自定义 PropertyDrawer，使其能够：
///   1. 在 Inspector 中绘制支持拖放的 ObjectField
///   2. 在赋值时验证拖入的对象是否实现了指定接口
///   3. 将合法的 MonoBehaviour/ScriptableObject 引用存储到字段中
/// 
/// 使用示例：
/// [SerializeField, RequireInterface(typeof(IDamageable))]
/// private UnityEngine.Object damageTarget; // ⚠️ 字段类型必须是 UnityEngine.Object 或其子类
/// 
/// ⚠️ 关键约束：
/// 被标记的字段类型不能是接口本身（如 IDamageable），
/// 必须是 UnityEngine.Object（或 MonoBehaviour/ScriptableObject），
/// 因为 Unity 只能序列化具体对象引用，不能序列化纯接口引用
/// </summary>
[AttributeUsage(AttributeTargets.Field)] // ✅ 限制只能应用于字段，防止误用于方法/类/属性
public class RequireInterfaceAttribute : PropertyAttribute
{
    /// <summary>
    /// 要求的接口类型（只读）
    /// 
    /// ✅ 使用 readonly 防止运行时被意外修改
    /// PropertyDrawer 通过 attribute.InterfaceType 读取此值，
    /// 用于 typeof() 检查和 Editor GUI 的类型过滤
    /// </summary>
    public readonly Type InterfaceType;

    /// <summary>
    /// 构造函数：接收接口类型作为参数
    /// 
    /// ✅ 编译期/加载期断言：
    /// Debug.Assert 在编辑器模式下如果传入非接口类型会立即报错，
    /// 提供即时反馈而非等到 PropertyDrawer 运行时才崩溃
    /// 
    /// ⚠️ 注意：Debug.Assert 仅在 UNITY_EDITOR 和 Development Build 中生效，
    /// Release 构建中会被剥离。如需运行时强校验应改用 throw ArgumentException
    /// </summary>
    public RequireInterfaceAttribute(Type interfaceType)
    {
        // 防御性检查：确保传入的确实是接口类型
        // 错误用法示例：[RequireInterface(typeof(Monobehaviour))] ← 这不是接口
        Debug.Assert(
            interfaceType.IsInterface, 
            $"{nameof(interfaceType)} needs to be an interface."
        );
        
        InterfaceType = interfaceType;
    }
}