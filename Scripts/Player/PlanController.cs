using UnityEngine;
using System.Collections;
using UnityEngine.UI;

/// <summary>
/// 玩家飞行控制器。
/// 核心思路：不直接修改飞机的位置或旋转，而是每一物理帧在机身上、
/// 机翼、尾翼等五个"施力点"施加力，让刚体自己去计算出速度和姿态。
/// 因为力作用在偏离重心的位置上会产生力矩（力矩 = 位置 × 力），
/// 所以飞机才能做出俯仰和滚转这种姿态变化，而不是像平移一样移动。
/// 所有施力都放在 FixedUpdate 里，保证不同帧率下手感一致。
/// </summary>
public class PlanController : MonoBehaviour
{
    // 尾焰粒子，加速时把存活时间和发射量调大，做出喷气增强的效果
    public ParticleSystem airplanTail;

    private GameObject box;                 // 预留变量，当前未使用（死代码）
    private Transform forceHead;            // 机头施力点：给持续前推力
    private Transform forceLeftAirfoil;     // 左机翼施力点：给升力
    private Transform forceRightAirfoil;    // 右机翼施力点：给升力
    private Transform forceLeftTailfoil;    // 左尾翼施力点：给配平力 / 操纵力
    private Transform forceRightTailfoil;   // 右尾翼施力点：给配平力 / 操纵力
    private Transform thisTransform;        // 缓存的 Transform，避免每帧 GetComponent
    private Rigidbody thisRigidbody;        // 刚体，所有力都加在它身上

    // 机头基础推力，值越大加速度越快
    private float speed = 350.0f;

    /// <summary>
    /// 初始化：找到五个施力点（它们是飞机模型下的空物体，只用来确定施力位置），
    /// 并缓存 Transform 和 Rigidbody。
    /// </summary>
	void Start () {

        box = GameObject.Find("Plan");   // 预留，未使用

        // 按名字在子物体里找施力点
        forceHead = transform.Find("ForceHead");
        forceLeftAirfoil = transform.Find("ForceLeftAirFiol");
        forceRightAirfoil = transform.Find("ForceRightAirFiol");
        forceLeftTailfoil = transform.Find("ForceLeftTailFiol");
        forceRightTailfoil = transform.Find("ForceRightTailFiol");

        thisTransform = GetComponent<Transform>();
        thisRigidbody = GetComponent<Rigidbody>();
	}

    /// <summary>
    /// 每物理帧（固定步长，默认 0.02 秒）施加所有力。
    /// 分四组：持续力、俯仰输入、滚转输入、加速输入。
    /// </summary>
	void FixedUpdate () {

        // ---------- 第一组：每帧都有的持续力 ----------

        // 机头：沿飞机自身前方持续推力，让飞机有前进速度
        thisRigidbody.AddForceAtPosition(thisTransform.forward * speed, forceHead.position);
        // 左右机翼：沿飞机自身上方给升力，抵消重力、维持高度
        thisRigidbody.AddForceAtPosition(thisTransform.up * 11.0f, forceLeftAirfoil.position);
        thisRigidbody.AddForceAtPosition(thisTransform.up * 11.0f,forceRightAirfoil.position);
        // 左右尾翼：给一点向上的配平力，让机尾微微抬起，机身保持水平
        thisRigidbody.AddForceAtPosition(thisTransform.up * 5.0f, forceLeftTailfoil.position);
        thisRigidbody.AddForceAtPosition(thisTransform.up * 5.0f, forceRightTailfoil.position);

        // ---------- 第二组：W / S 控制俯仰 ----------

        // W：两个尾翼同时加向上的力 → 机尾抬起 → 机头向下 → 俯冲
        if (Input.GetKey(KeyCode.W)) {
            thisRigidbody.AddForceAtPosition(thisTransform.up * 5.0f, forceLeftTailfoil.position);
            thisRigidbody.AddForceAtPosition(thisTransform.up * 5.0f, forceRightTailfoil.position);
        }

        // S：两个尾翼同时加向下的力 → 机尾下压 → 机头抬起 → 爬升
        if (Input.GetKey(KeyCode.S))
        {
            thisRigidbody.AddForceAtPosition(thisTransform.up * -5.0f, forceLeftTailfoil.position);
            thisRigidbody.AddForceAtPosition(thisTransform.up * -5.0f, forceRightTailfoil.position);
        }

        // ---------- 第三组：A / D 想实现滚转 ----------

        // 注意：这里两个尾翼被施加的是"同方向"的力（-right * -5 等于 +right * 5），
        // 所以实际效果更接近横向平移 / 偏航，而不是真正的滚转。
        // 真正要滚转，应该让两侧受力方向相反，或者直接加力矩。
        if (Input.GetKey(KeyCode.A))
        {
            thisRigidbody.AddForceAtPosition(thisTransform.right * 5.0f, forceLeftTailfoil.position);
            thisRigidbody.AddForceAtPosition(-thisTransform.right * -5.0f, forceRightTailfoil.position);
        }

        if (Input.GetKey(KeyCode.D))
        {
            thisRigidbody.AddForceAtPosition(-thisTransform.right * 5.0f,forceLeftTailfoil.position);
            thisRigidbody.AddForceAtPosition(thisTransform.right * -5.0f, forceRightTailfoil.position);
        }

        // ---------- 第四组：空格加速 ----------

        // 只有游戏处于"进行中"状态才允许加速，暂停和结算时按空格无效
        if (Input.GetKey(KeyCode.Space) && GameManager._instance.gameState == GameState.Play)
        {
            // 额外来一股向前的推力
            thisRigidbody.AddForceAtPosition(thisTransform.forward * 380.0f, forceHead.position);

            // 表现层：尾焰变长、变密
            airplanTail.startLifetime = 0.5f;
            airplanTail.emissionRate = 180;

            // 打开速度线 UI 动画
			UIManager._instance.addSpeedRot.enabled=true;

            // 播放加速音效，避免重复触发
            if(!SoundManager._instance.addSpeedSound.isPlaying)
            {
                SoundManager._instance.addSpeedSound.Play();
            }
        }
        else {
            // 松开加速：尾焰恢复、音效暂停、速度线关闭
            airplanTail.startLifetime = 0.05f;
            airplanTail.emissionRate = 80;
            SoundManager._instance.addSpeedSound.Pause();
			UIManager._instance.addSpeedRot.enabled=false;

        }
	}
}
