using UnityEngine;

/// <summary>
/// 【可受伤害的场景组件】
/// 
/// 核心作用：
/// 作为 IDamageable 接口的 MonoBehaviour 实现，代表场景中实际存在的、
/// 可交互的游戏实体（如敌人、玩家、可破坏物）。
/// 
/// 与 DamageableAsset (SO) 的互补关系：
/// - DamageableComponent: 运行时实体，有生命周期，依附于 GameObject
/// - DamageableAsset: 持久化数据资产，无生命周期，存储于 Assets 目录
/// 两者共同证明了 InterfaceReference 的多态解耦能力
/// 
/// 在 Example.cs 中的验证对应：
/// ✅ InterfaceReference<IDamageable, MonoBehaviour> 可拖入此组件
/// ❌ InterfaceReference<IDamageable, ScriptableObject> 不可拖入此组件
/// ✅ [RequireInterface(typeof(IDamageable))] + MonoBehaviour 字段可拖入
/// </summary>
public class DamageableComponent : MonoBehaviour, IDamageable
{
    /// <summary>
    /// 实现 IDamageable 契约
    /// 
    /// 💡 MB 实现 vs SO 实现的本质区别：
    /// - MB 的 Damage() 作用于"这个特定的场景实例"
    ///   每个挂载了此组件的 GameObject 都有独立的状态
    /// - SO 的 Damage() 作用于"全局共享的资产模板"
    ///   所有引用同一 SO 的地方共享状态（通常是 bug）
    /// 
    /// 生产环境扩展方向：
    /// - 添加 [SerializeField] private int maxHealth / currentHealth
    /// - 触发受伤动画、音效、粒子特效
    /// - 当 currentHealth <= 0 时触发死亡/销毁逻辑
    /// - 通过事件/回调通知 UI 更新血条
    /// </summary>
    public void Damage(int amount)
    {
        // ⚠️ 注意：这里使用字符串插值会产生 GC Alloc
        // 在生产代码的高频调用路径中应改用 StringBuilder 或 ZString 等零分配方案
        // 此处仅为教程演示，保持简洁可读
        Debug.Log($"DamageableComponent took {amount} damage.");
    }
}