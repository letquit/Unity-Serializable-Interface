using UnityEngine;

/// <summary>
/// 【可受伤害的 ScriptableObject 资产】
/// 
/// 核心作用：
/// 作为 IDamageable 接口的 SO 实现，用于验证接口序列化方案
/// 对 ScriptableObject 的支持。与 MonoBehaviour 实现（如 DamageableComponent）
/// 形成互补，证明接口引用的多态性和资产类型无关性。
/// 
/// 使用场景：
/// - 配置驱动的伤害系统（如武器基础伤害、Buff 伤害值）
/// - 不依赖场景实体的纯数据型可交互对象
/// - 测试 InterfaceReference<IDamageable, ScriptableObject> 的类型约束
/// </summary>
[CreateAssetMenu(
    fileName = "DamageableAsset",                          // 默认文件名
    menuName = "SerializeInterface/Example/IDamageable"     // Project 窗口右键菜单路径
)]
public class DamageableAsset : ScriptableObject, IDamageable
{
    /// <summary>
    /// 实现 IDamageable 契约
    /// 
    /// ⚠️ SO 的特殊性：
    /// ScriptableObject 是持久化资产而非运行时实体，
    /// 对其调用 Damage() 通常用于：
    ///   - 编辑期测试/预览
    ///   - 作为"伤害模板"被运行时组件读取后转发给实际目标
    ///   - 演示用途（本例仅打印日志）
    /// 
    /// 生产环境中，SO 的 Damage() 更可能修改自身持久化数据
    /// （如耐久度），或返回计算结果而非直接产生游戏效果
    /// </summary>
    public void Damage(int amount)
    {
        Debug.Log($"DamageableAsset took {amount} damage.");
    }
}