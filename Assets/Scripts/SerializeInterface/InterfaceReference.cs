using System;
using UnityEngine;
// 别名：将 UnityEngine.Object 简写为 Object，避免与 System.Object 冲突
using Object = UnityEngine.Object;

/// <summary>
/// 一个可序列化的接口引用包装器。
/// 允许在 Unity Inspector 中通过拖拽赋值 TObject 类型的对象，
/// 同时在代码中以 TInterface 类型安全地访问该对象。
/// </summary>
/// <typeparam name="TInterface">期望的接口类型</typeparam>
/// <typeparam name="TObject">用于序列化的 Unity 对象基类约束（如 MonoBehaviour, ScriptableObject）</typeparam>
[Serializable] // 标记为可序列化，使其能在 Inspector 中显示
public class InterfaceReference<TInterface, TObject> 
    where TObject : Object      // 约束：必须是 Unity 对象（支持序列化、null 检查等）
    where TInterface : class    // 约束：必须是引用类型（接口属于引用类型）
{
    /// <summary>
    /// 实际存储的序列化字段。
    /// HideInInspector: 隐藏原始字段，防止用户绕过类型检查直接赋值不合规的对象。
    /// </summary>
    [SerializeField, HideInInspector] 
    private TObject underlyingValue;

    /// <summary>
    /// 以接口类型暴露的值。这是日常使用的主要属性。
    /// </summary>
    public TInterface Value
    {
        get => underlyingValue switch
        {
            // 1. 未赋值时返回 null（Unity 对象的 null 是重载过的，这里兼容了 C# null 和 Unity destroyed 状态）
            null => null,
            
            // 2. 正常情况：底层对象实现了目标接口，安全转换并返回
            TInterface @interface => @interface,
            
            // 3. 异常情况：赋值的对象没有实现接口，抛出明确错误
            // 这通常发生在通过 UnderlyingValue 或反射绕过了检查时
            _ => throw new InvalidOperationException(
                $"{underlyingValue} needs to implement interface {nameof(TInterface)}")
        };
        
        set => underlyingValue = value switch
        {
            // 允许设置为 null
            null => null,
            
            // 传入的值既是接口类型又是合法的 TObject，安全存储
            TObject newValue => newValue,
            
            // 传入的值虽然是接口但不是 TObject 类型（例如纯 C# 类实现了接口但不是 Unity 对象）
            _ => throw new ArgumentException(
                $"{value} needs to be of type {typeof(TObject)}.", string.Empty)
        };
    }

    /// <summary>
    /// 暴露底层的序列化对象。
    /// 主要用于 PropertyDrawer / CustomEditor 中对序列化值进行读写操作，
    /// 或者在确认类型安全的前提下直接访问原始 Unity 对象。
    /// </summary>
    public TObject UnderlyingValue
    {
        get => underlyingValue;
        set => underlyingValue = value;
    }
    
    // 无参构造器（序列化/反序列化需要）
    public InterfaceReference() { }
    
    // 通过具体的 Unity 对象构造（会隐式依赖 getter 中的接口检查）
    public InterfaceReference(TObject target) => underlyingValue = target;
    
    // 通过接口实例构造，使用 as 安全转换
    // 如果传入的接口实现者不是 TObject 类型，underlyingValue 将为 null
    public InterfaceReference(TInterface @interface) => underlyingValue = @interface as TObject;
}

/// <summary>
/// 便捷子类：当不需要限定具体 Unity 对象类型时使用。
/// 默认 TObject = UnityEngine.Object，即接受所有 Unity 可序列化对象。
/// 用法示例：InterfaceReference<IMyService> 代替 InterfaceReference<IMyService, Object>
/// </summary>
[Serializable]
public class InterfaceReference<TInterface> 
    : InterfaceReference<TInterface, Object> 
    where TInterface : class { }