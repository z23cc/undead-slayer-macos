using UnityEngine;

/// <summary>
/// 技能图标冷却进度遮罩与魂力不足状态控制器，通过动态偏移网格 UV 呈现冷却填充并在就绪时通知技能栏。
/// </summary>
public class Icon_FillBox : MonoBehaviour
{
	private int slotindex;

	private float max_cooltime = 100f;

	private float cur_cooltime;

	private float scaleratio;

	private float cur_moveUV;

	private float prev_moveUV;

	private bool isthisready;

	private Vector3 originPos;

	private Icon_Skill script_skillcontrol;

	private Mesh thismesh;

	private Vector2[] originUV = new Vector2[4];

	private Vector2[] resetUV = new Vector2[4];

	/// <summary>
	/// 缓存技能栏控制器与网格实例，保存正常就绪态 UV 和冷却起始遮罩 UV。
	/// </summary>
	private void Awake()
	{
		script_skillcontrol = GameObject.FindWithTag("icon_skill").GetComponent<Icon_Skill>();
		thismesh = GetComponent<MeshFilter>().mesh;
		originUV = thismesh.uv;
		resetUV = new Vector2[4]
		{
			new Vector2(0.6875f, 0.375f),
			new Vector2(0.75f, 0.375f),
			new Vector2(0.6875f, 0.3125f),
			new Vector2(0.75f, 0.3125f)
		};
	}

	/// <summary>
	/// 绑定技能槽位索引与最大冷却时间，并计算每秒对应的 UV 滚动速率（单格高度 1/16 = 0.0625）。
	/// </summary>
	public void SkillKind(int _slotindex, float _cooltime)
	{
		slotindex = _slotindex;
		max_cooltime = _cooltime;
		scaleratio = 0.0625f / max_cooltime;
		cur_cooltime = max_cooltime;
	}

	/// <summary>
	/// 切换为魂力不足的暗色遮罩 UV（向图集左侧偏移 1/16 格）。
	/// </summary>
	public void SoulLack()
	{
		thismesh.uv = new Vector2[4]
		{
			resetUV[0] - Vector2.right * 0.0625f,
			resetUV[1] - Vector2.right * 0.0625f,
			resetUV[2] - Vector2.right * 0.0625f,
			resetUV[3] - Vector2.right * 0.0625f
		};
	}

	/// <summary>
	/// 魂力充足时恢复图标原始高亮 UV。
	/// </summary>
	public void SoulFull()
	{
		thismesh.uv = originUV;
	}

	/// <summary>
	/// 释放技能后重置冷却计时并覆盖满格冷却遮罩。
	/// </summary>
	public void ResetScale()
	{
		cur_cooltime = 0f;
		thismesh.uv = resetUV;
	}

	/// <summary>
	/// 每帧按冷却进度向下步进 UV 遮罩（阈值 0.002 节流更新），冷却完成后通知 Icon_Skill 解除禁用。
	/// </summary>
	private void Update()
	{
		if (cur_cooltime < max_cooltime)
		{
			float cdSpeed = RogueliteBoons.GetCooldownSpeedMultiplier();
			float stepDt = Time.deltaTime * cdSpeed;
			cur_moveUV += scaleratio * stepDt;
			if (cur_moveUV - prev_moveUV > 0.002f)
			{
				thismesh.uv = new Vector2[4]
				{
					resetUV[0] - new Vector2(0f, cur_moveUV),
					resetUV[1] - new Vector2(0f, cur_moveUV),
					resetUV[2] - new Vector2(0f, cur_moveUV),
					resetUV[3] - new Vector2(0f, cur_moveUV)
				};
				prev_moveUV = cur_moveUV;
			}
			cur_cooltime += stepDt;
			isthisready = false;
		}
		else if (!isthisready)
		{
			cur_moveUV = 0f;
			prev_moveUV = 0f;
			thismesh.uv = originUV;
			cur_cooltime = max_cooltime;
			isthisready = true;
			script_skillcontrol.Skill_Possible(slotindex);
		}
	}
}
