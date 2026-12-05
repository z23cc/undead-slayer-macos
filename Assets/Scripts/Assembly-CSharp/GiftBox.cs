using UnityEngine;

/// <summary>
/// 关卡结算奖励宝箱控制器，依据通关奖励码播放宝箱掉落、开启与光球飞升特效，并派发武器/防具或宝石奖励。
/// </summary>
public class GiftBox : MonoBehaviour
{
	public Transform ef_risingitem;

	private bool itemrising;

	public Texture spbox;

	public Transform inven_gem;

	public Transform inven_weapon;

	public AudioClip snd_drop;

	public AudioClip snd_open;

	private Vector3 targetpos;

	private Vector3 directionVector;

	private int isclear;

	private float homingdelay;

	private bool drop_impact;

	/// <summary>
	/// 读取结算奖励码（isclear）：&lt;=0 保持隐藏，&gt;100 切换为特殊装备宝箱贴图，随后排队播放掉落动画。
	/// </summary>
	private void Start()
	{
		targetpos = -Vector3.up * 0.6f + Vector3.forward * 0.2f;
		directionVector = Vector3.up * 0.5f;
		base.GetComponent<Animation>()["invisible"].speed = 0.06f;
		base.GetComponent<Animation>()["open_box"].speed = 0.25f;
		isclear = GameObject.FindWithTag("ui").GetComponent<UI_result>().isclear;
		if (isclear <= 0)
		{
			base.GetComponent<Animation>()["invisible"].wrapMode = WrapMode.ClampForever;
			base.GetComponent<Animation>().Play("invisible");
			return;
		}
		if (isclear > 100)
		{
			base.transform.GetChild(2).GetComponent<Renderer>().material.mainTexture = spbox;
			base.transform.localScale = Vector3.one;
		}
		base.GetComponent<Animation>().Play("invisible");
		AnimationState queuedAnimState = base.GetComponent<Animation>().PlayQueued("drop");
		queuedAnimState.speed = 0.3f;
		queuedAnimState = base.GetComponent<Animation>().PlayQueued("drop_i");
		queuedAnimState.speed = 0.3f;
	}

	/// <summary>
	/// 打开宝箱并启动奖励光球抛物飞升特效。
	/// </summary>
	public void OpenBox()
	{
		base.GetComponent<AudioSource>().PlayOneShot(snd_open);
		base.GetComponent<Animation>().Play("open_box");
		itemrising = true;
		ef_risingitem.GetComponent<LegacyParticleEmitter>().emit = true;
	}

	/// <summary>
	/// 监听落地音效触发与开启后 1.5 秒光球轨迹动画，结束后根据奖励码展示装备/防具或宝石弹窗。
	/// </summary>
	private void Update()
	{
		if (!drop_impact)
		{
			if (base.GetComponent<Animation>().IsPlaying("drop_i"))
			{
				drop_impact = true;
				base.GetComponent<AudioSource>().PlayOneShot(snd_drop);
			}
		}
		else
		{
			if (!itemrising)
			{
				return;
			}
			if (homingdelay < 1.5f)
			{
				homingdelay += Time.deltaTime;
				ef_risingitem.position += directionVector * Time.deltaTime;
				directionVector += targetpos * Time.deltaTime;
				return;
			}
			// 奖励码编码：>100 时百位为 1 表示武器、其余表示防具，低两位为索引；<=100 为宝石奖励
			if (isclear > 100)
			{
				inven_weapon.gameObject.SetActive(true);
				int rewardCategory = isclear / 100;
				if (rewardCategory == 1)
				{
					inven_weapon.GetComponent<Inventory_Weapon>().GetWeapon(isclear % 100);
				}
				else
				{
					inven_weapon.GetComponent<Inventory_Weapon>().GetArmor(isclear % 100);
				}
			}
			else
			{
				inven_gem.gameObject.SetActive(true);
				inven_gem.GetComponent<Inventory_Gem>().GetItem();
			}
			ef_risingitem.position = new Vector3(ef_risingitem.position.x, 0.2f, ef_risingitem.position.z);
			ef_risingitem.GetComponent<LegacyParticleEmitter>().emit = false;
			itemrising = false;
		}
	}
}
