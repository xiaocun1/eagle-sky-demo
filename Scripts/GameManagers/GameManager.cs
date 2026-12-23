using UnityEngine;
using System.Collections;

/// <summary>
/// 游戏全局状态。
/// 整个游戏只有 5 个状态，所有脚本都通过读取这个状态来决定"我现在该不该响应输入"。
/// 好处是暂停、结算这类全局行为只需要改一个字段，不用在每个脚本里各写一套开关。
/// </summary>
public enum GameState {
    Menu,   // 主菜单
    Play,   // 游戏进行中
    Over,   // 失败
    Pause,  // 暂停
    Win     // 胜利
}

/// <summary>
/// 全局游戏管理器（单例）。
/// 负责：状态机、分数与击杀数、高度与敌机距离计算、暂停/结算时的 UI 与时间缩放。
/// 其他脚本通过 GameManager._instance 访问它。
/// </summary>
public class GameManager : MonoBehaviour {

    public static GameManager _instance;    // 单例实例

    public GameState gameState = GameState.Play;   // 当前状态

    private GameObject[] enemys;    // 场景里所有带 Enemy 标签的物体（每帧刷新）
    private GameObject[] bosses;    // 场景里所有带 Boss 标签的物体（每帧刷新）

    public float distanceEnemy=3000.0f;   // 到最近敌人的距离，给 HUD 显示
    public int score = 0;                 // 功勋（分数）
    public int killCount = 0;             // 击杀数
	public int height=10;                 // 相对高度，给 HUD 显示

    private float timer = 0.0f;           // 结算界面延迟显示的计时器
    public bool judgeGamePause = false;   // 暂停开关（Esc 取反）

    public GameObject overUI;   // 失败界面
    public GameObject winUI;    // 胜利界面
    public GameObject PuaseUI;  // 暂停界面（原代码拼写如此）

    /// <summary>初始化：注册单例，重置分数、击杀数、高度。</summary>
	void Start () {
		_instance = this;
        score = 0;
		killCount = 0;
		height = 10;
	}

    /// <summary>
    /// 每帧：刷新敌人列表、判断游戏结束、计算距离和高度，
    /// 然后根据当前状态统一处理时间缩放和界面显示。
    /// </summary>
	void Update () {

        // 每帧重新查找一遍敌人（简单但性能一般，敌人多时应该用事件或列表维护）
        enemys = GameObject.FindGameObjectsWithTag("Enemy");
        bosses = GameObject.FindGameObjectsWithTag("Boss");

        // 判断敌人是否飞过底线（z < -2100 视为漏怪，直接失败）
        GameOver();

        // 计算到最近敌人的距离
        distanceEnemy= DistanceEnemySyetem();

        // 计算相对高度：飞机世界坐标 y 减去 11
		if(GameObject.Find("Plan")!=null)
		{
		height = (int)GameObject.Find ("Plan").transform.position.y-11;
		}

        // 倒计时耗尽也算失败
        if(UIManager._instance.gamePoorTimer<0)
        {
            gameState = GameState.Over;
        }

        // ---------- 失败状态 ----------
        if(gameState==GameState.Over)
        {
            if(DamageManager._instance.Player!=null)
            {
                // 播放玩家爆炸
                DamageManager._instance.GiveOver();
            }

            // 保存最高分
            SaveScore._instance.ShowHeightScore(score);

            // 关掉各种提示
            UIManager._instance.alarmText.SetActive(false);
            UIManager._instance.judgeShor0 = false;
            UIManager._instance.judgeShor1 = false;
            UIManager._instance.judgeShor2 = false;

            // 延迟 1.2 秒再弹失败界面，让爆炸动画先播完
            timer += Time.deltaTime;
            if(timer>1.2f)
            {
                overUI.SetActive(true);
                Time.timeScale = 0;   // 冻结时间
                timer = 0;
            }
        }

        // ---------- 进行中 ----------
        if (gameState == GameState.Play)
        {
            PuaseUI.SetActive(false);
            overUI.SetActive(false);
            Time.timeScale = 1;       // 恢复正常时间
        }

        // 高度过低或过高时显示警告文字
        if (gameState == GameState.Play && height < 1000)
        {
            UIManager._instance.stateErrorText.enabled = false;
        }
        else {
            UIManager._instance.stateErrorText.enabled = true;
        }

        // ---------- 菜单：时间正常 ----------
        if(gameState==GameState.Menu)
        {
            Time.timeScale = 1;
        }

        // ---------- 胜利：延迟 2 秒弹界面 ----------
        if (gameState == GameState.Win)
        {
            timer += Time.deltaTime;
            if (timer > 2)
            {
                winUI.SetActive(true);
                Time.timeScale = 0;
                timer = 0;
            }
        }

        // ---------- 暂停：冻结时间并显示面板 ----------
        if(gameState==GameState.Pause)
        {
            UIManager._instance.judgeShor0 = false;
            UIManager._instance.judgeShor1 = false;
            UIManager._instance.judgeShor2 = false;

            Time.timeScale = 0;
            PuaseUI.SetActive(true);
        }

	}

    /// <summary>击毁一个敌人：加 50 功勋，击杀数 +1。</summary>
    public void AddScore() 
    {
        score += 50;
		killCount += 1;
    }

    /// <summary>
    /// 判断失败：任何敌人或 BOSS 飞过 z = -2100 这条线，就判负。
    /// 相当于"敌人突破防线"。
    /// </summary>
    public void GameOver() 
    {
        for (int i = 0; i < enemys.Length;i++ )
        {
            if(enemys[i].transform.position.z<-2100)
            {
                gameState = GameState.Over;
            }
        }

        for (int i = 0; i < bosses.Length; i++)
        {
            if(bosses[i].transform.position.z < -2100)
            {
                gameState = GameState.Over;
            }
        }
    }

    /// <summary>
    /// 计算到最近敌人的距离。
    /// 这里用的是敌人 z 坐标加 2100 的近似值，而不是真实的三维距离，
    /// 因为空战里主要关心"还有多远撞上"，z 轴方向最直观。
    /// </summary>
    public float DistanceEnemySyetem() 
    {
        float min = 3000.0f;
        float minBoss = 3000.0f;
        float minEnemy = 3000.0f;

        if (enemys != null)
        {
            for (int i = 0; i < enemys.Length; i++)
            {
                if (minEnemy > enemys[i].transform.position.z+2100)
                {
                    minEnemy = enemys[i].transform.position.z+2100;
                }
            }
        }

        if (bosses != null)
        {
            for (int i = 0; i < bosses.Length; i++)
            {
                if (minBoss > bosses[i].transform.position.z + 2100)
                {
                    minBoss = bosses[i].transform.position.z + 2100;
                }
            }
        }

        // 取小怪和 BOSS 中更近的那个
        if (minBoss < minEnemy)
        {
            min = minBoss;
        }
        else {
            min = minEnemy;
        }
        return min;
    }
}
