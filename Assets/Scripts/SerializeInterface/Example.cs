using System;
using System.Collections.Generic;
using UnityEngine;
// 别名：避免 UnityEngine.Object 与 System.Object 命名冲突
using Object = UnityEngine.Object;

/// <summary>
/// 【示例接口】可受伤害对象的契约
/// 用于演示如何在 Inspector 中序列化并引用实现了此接口的对象
/// </summary>
public interface IDamageable
{
    void Damage(int amount);
}

/// <summary>
/// 【演示组件】展示两种接口序列化方案的完整用法对比
/// 
/// 方案 A: [RequireInterface] Attribute + 具体类型字段
///   ✅ 优点：字段类型直观，无需额外包装类
///   ❌ 缺点：需要自定义 PropertyDrawer 才能在 Inspector 中生效；
///           运行时需手动强转 (IDamageable)field
/// 
/// 方案 B: InterfaceReference<T> 包装器
///   ✅ 优点：类型安全，getter 直接返回接口，无需强转；
///           可通过泛型参数精确限制 Unity 对象子类型
///   ❌ 缺点：多一层包装，调试时查看值需展开 .Value
/// </summary>
public class Example : MonoBehaviour
{
    // ==================== 数组对比 ====================
    
    /// <summary>
    /// 方案A - 数组：使用 Attribute 标记 MonoBehaviour 数组
    /// ⚠️ 字段类型限定为 MonoBehaviour，无法引用 ScriptableObject
    /// 即使某个 SO 实现了 IDamageable，Inspector 中也无法拖入
    /// </summary>
    [RequireInterface(typeof(IDamageable))]
    public MonoBehaviour[] ReferenceWithAttributeArray;
    
    /// <summary>
    /// 方案B - 数组：使用 InterfaceReference 包装器数组
    /// ✅ 默认 TObject=Object，可同时接受 MB 和 SO
    /// ✅ 每个元素通过 .Value 直接获取 IDamageable，无需强转
    /// </summary>
    public InterfaceReference<IDamageable>[] ReferenceArray;

    // ==================== List 对比 ====================
    
    /// <summary>
    /// 方案A - List：使用 Attribute 标记 Object List
    /// ✅ 字段类型为 Object，比 MonoBehaviour[] 更灵活
    /// ⚠️ 但同样依赖 PropertyDrawer 做 Inspector 校验
    /// </summary>
    [RequireInterface(typeof(IDamageable))]
    public List<Object> ReferenceWithAttributeList;
    
    /// <summary>
    /// 方案B - List：InterfaceReference 包装器 List
    /// ✅ 类型安全 + 灵活的 Unity 对象基类
    /// </summary>
    public List<InterfaceReference<IDamageable>> ReferenceList;

    // ==================== 泛型约束精确控制 ====================
    
    /// <summary>
    /// 方案B 独有优势：通过第二个泛型参数限制只能引用 ScriptableObject
    /// 适用场景：配置数据驱动的伤害源（如 BuffConfig、WeaponStats）
    /// Inspector 中拖入 MonoBehaviour 会被拒绝
    /// </summary>
    public InterfaceReference<IDamageable, ScriptableObject> ReferenceRestrictedToScriptableObject;
    
    /// <summary>
    /// 限制只能引用 MonoBehaviour
    /// 适用场景：场景中的实体组件（如 EnemyHealth、PlayerShield）
    /// </summary>
    public InterfaceReference<IDamageable, MonoBehaviour> ReferenceRestrictedToMonoBehaviour;
    
    /// <summary>
    /// 极致约束：只接受 DamageableComponent 这一个具体类
    /// ⚠️ 这实际上退化为直接声明 DamageableComponent 字段，
    /// 失去了接口的多态意义。仅用于演示泛型约束的上限
    /// </summary>
    public InterfaceReference<IDamageable, DamageableComponent> damageable;

    // ==================== Attribute 方案的类型限制 ====================
    
    /// <summary>
    /// 方案A：字段类型本身限制了只能引用 MonoBehaviour
    /// 即使 Attribute 指定了 IDamageable，SO 实现者也无法被赋值
    /// </summary>
    [RequireInterface(typeof(IDamageable))]
    public MonoBehaviour AttributeRestrictedToMono;

    /// <summary>
    /// 方案A：字段类型限制为 ScriptableObject
    /// 与上面相反，MB 实现者无法被赋值
    /// 💡 结论：Attribute 方案的灵活性完全取决于字段类型的选择
    /// </summary>
    [RequireInterface(typeof(IDamageable))]
    public ScriptableObject AttributeRestrictedToSO;

    private void Start()
    {
        // ✅ 方案B 的核心优势：.Value 直接返回 IDamageable
        // 无需 (IDamageable)damageable 这样的显式强转
        // 如果底层对象未实现接口，此处会抛出 InvalidOperationException（快速失败）
        damageable.Value.Damage(10);
        
        // ✅ 可以无缝赋值给接口变量，完全符合面向接口编程范式
        IDamageable d = damageable.Value;
        d.Damage(10);
        
        // 对比：如果使用方案A，等价写法为：
        // ((IDamageable)AttributeRestrictedToMono).Damage(10);
        // 每次访问都需要强转，且没有运行时的接口合规性检查
    }
}