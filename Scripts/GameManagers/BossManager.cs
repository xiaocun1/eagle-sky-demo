using UnityEngine;
using System.Collections;

/// <summary>
/// BOSS 管理器（单例）。
/// 只做三件事：保存 BOSS 血量、每帧计算 BOSS 到玩家的距离（给 BossGun 判断射程用）、
/// 血量归零时加分并把游戏状态切到胜利。
/// 注意：这里并没有"多阶段"逻辑，BOSS 的行为只有血量判定和距离判定。
/// </summary>
public class BossManager : MonoBehaviour
{
    public static BossManager _instance;    // 单例
    public int bossHP = 3000;               // BOSS 总血量
    private GameObject boss;                // 场景里的 BOSS 对象
    public float bossPlayerDistance;        // BOSS 到玩家的距离

	void Start () {
        _instance = this;
	}

	void Update () {
        // 每帧重新找一次 BOSS（对象可能被销毁）
        boss=GameObject.Find("Boss");

        // 计算 BOSS 与玩家的距离，BossGun 会读这个值判断是否开火
        if(boss!=null&&DamageManager._instance.Player!=null)
        {
            bossPlayerDistance = Vector3.Distance(boss.transform.position, DamageManager._instance.Player.transform.position);
        }
        JudgeBossState();
	}

    /// <summary>血量小于 0 判定胜利：加分并切换游戏状态。</summary>
    void JudgeBossState() 
    {
        if (bossHP < 0)
        {
            GameManager._instance.AddScore();
            GameManager._instance.gameState = GameState.Win;
        }
    }
}
