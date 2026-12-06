using UnityEngine;

/// <summary>
/// 副将换将替身模型控制器：在主角与副将切换进场、退场或副将阵亡时播放过渡演出动画，
/// 并装配对应副将外观子节点与专属武器模型。
/// </summary>
public class General_dummy : MonoBehaviour
{
	public Transform shadow;

	public Transform r_hand;

	public Transform l_hand;

	private Transform general_weapon;

	private Transform mytransform;

	private Animation myanimation;

	private Cha_Control script_cha;

	private Transform cha1;

	public Transform bip01;

	private bool changeready;

	private bool jumpatk;

	private bool dead;

	private int generalkind;

	/// <summary>缓存组件、配置进退场及死亡动画速度，并为副将骨骼生成地面阴影。</summary>
	private void Awake()
	{
		mytransform = base.transform;
		myanimation = base.GetComponent<Animation>();
		myanimation["change_in"].speed = 0.3f;
		myanimation["change_out"].speed = 0.2f;
		myanimation["change_in_atk"].speed = 0.3f;
		myanimation["dead"].speed = 0.3f;
		cha1 = GameObject.FindWithTag("Player").transform;
		script_cha = cha1.GetComponent<Cha_Control>();
		Transform shadowInstance = (Transform)Object.Instantiate(shadow, mytransform.position, mytransform.rotation);
		shadowInstance.GetComponent<Shadow>().Pickparent(bip01, 1f);
	}

	/// <summary>初始隐藏替身并移至场外待机坐标 (6, 6, 6)。</summary>
	private void Start()
	{
		base.gameObject.SetActive(false);
		mytransform.position = Vector3.one * 6f;
	}

	/// <summary>按副将类型激活对应外观子节点并加载挂载武器；双刀类副将（_generalkind == 0）额外装配左手武器。</summary>
	public void SetCostume(int _generalkind, int _weaponindex)
	{
		generalkind = _generalkind;
		mytransform.GetChild(_generalkind + 1).gameObject.SetActive(true);
		GameObject weaponPrefab = Resources.Load("wp_general" + _weaponindex) as GameObject;
		general_weapon = (Transform)Object.Instantiate(weaponPrefab.transform, r_hand.position, r_hand.rotation);
		general_weapon.parent = r_hand;
		// _generalkind == 0 对应双刀流派（武器流派索引 general_kind + 1 = 1），需同时挂载左手武器
		if (_generalkind == 0)
		{
			general_weapon = (Transform)Object.Instantiate(weaponPrefab.transform, l_hand.position, l_hand.rotation);
			general_weapon.parent = l_hand;
		}
	}

	/// <summary>播放常规副将进场动画（change_in）；法杖类副将（generalkind == 4）同步开启武器拖尾。</summary>
	public void ShowIn()
	{
		base.gameObject.SetActive(true);
		myanimation.Play("change_in");
		changeready = true;
		if (generalkind == 4)
		{
			general_weapon.GetComponent<TrailRenderer>().enabled = true;
		}
	}

	/// <summary>播放带跃击衔接的副将进场动画（change_in_atk），并标记换将完成后接续攻击动作。</summary>
	public void ShowIn_atk()
	{
		base.gameObject.SetActive(true);
		myanimation.Play("change_in_atk");
		changeready = true;
		jumpatk = true;
		if (generalkind == 4)
		{
			general_weapon.GetComponent<TrailRenderer>().enabled = true;
		}
	}

	/// <summary>播放副将退场动画（change_out）；法杖类副将（generalkind == 4）同步开启武器拖尾。</summary>
	public void ShowOut()
	{
		base.gameObject.SetActive(true);
		myanimation.Play("change_out");
		if (generalkind == 4)
		{
			general_weapon.GetComponent<TrailRenderer>().enabled = true;
		}
	}

	/// <summary>副将阵亡演出：通知刷怪管理器记录副将阵亡、播放死亡动画并在 3 秒后销毁替身。</summary>
	public void Dead()
	{
		base.gameObject.SetActive(true);
		GameObject.FindWithTag("Respawn").GetComponent<Spawn>().GeneralDead();
		myanimation.Play("dead");
		dead = true;
		Object.Destroy(base.gameObject, 3f);
	}

	/// <summary>动画播放期间贴合主角位置；播放完毕后关闭拖尾、隐藏替身并回调 Cha_Control.ChangeFinish。</summary>
	private void Update()
	{
		if (dead)
		{
			return;
		}
		if (!myanimation.isPlaying)
		{
			if (generalkind == 4)
			{
				general_weapon.GetComponent<TrailRenderer>().enabled = false;
			}
			mytransform.position = Vector3.one * 6f;
			base.gameObject.SetActive(false);
			script_cha.ChangeFinish(changeready, jumpatk);
			changeready = false;
			jumpatk = false;
		}
		else
		{
			mytransform.position = cha1.position;
		}
	}
}
