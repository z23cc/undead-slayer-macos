using UnityEngine;

/// <summary>
/// 主角与副将武器模型管理器，负责加载单手/双持主武器、切换副将武器、临时切换技能远程/投掷武器以及收刀显隐控制。
/// </summary>
public class Cha_Weapon : MonoBehaviour
{
	private GameObject blade;

	private Transform mytransform;

	public Transform bowgun;

	public Transform spear;

	public Transform dummy_spine;

	public Transform sub_hand;

	private Transform current_blade;

	private Transform current_blade2;

	private Transform general_blade;

	private Transform general_blade2;

	private Transform current_weapon;

	private float showdelay;

	private bool changestart;

	private Transform c_bowgun;

	private Transform c_spear;

	private float finishtime;

	private short changespd = 1;

	public int dock;

	/// <summary>缓存主手挂点 Transform。</summary>
	private void Awake()
	{
		mytransform = base.transform;
	}

	/// <summary>非剧情手动装配模式（dock &lt; 2）下自动加载当前装备武器。</summary>
	private void Start()
	{
		if (dock < 2)
		{
			SetStageWeapon();
		}
	}

	/// <summary>剧情模式加载默认 0 号刀剑模型至背部挂点。</summary>
	public void SetStoryBlade()
	{
		blade = Resources.Load("wp_0") as GameObject;
		current_blade = (Transform)Object.Instantiate(blade.transform, dummy_spine.position, dummy_spine.rotation);
	}

	/// <summary>从存档读取武器编码（weaponKind * 100 + meshKind）并实例化背部主武器（含双持副武器）。</summary>
	public void SetStageWeapon()
	{
		if (current_blade != null)
		{
			Object.Destroy(current_blade.gameObject);
		}
		if (current_blade2 != null)
		{
			Object.Destroy(current_blade2.gameObject);
		}
		// 编码规则：百位及以上为武器大类（1=双持刀剑），低两位为外观模型编号
		int weaponKindAndMesh = Crypto.Load_int_key(SaveKeys.EquippedWeaponKindAndMesh);
		int weaponKind = (int)((float)weaponKindAndMesh * 0.01f);
		int meshKind = weaponKindAndMesh % 100;
		blade = Resources.Load("wp_" + meshKind) as GameObject;
		current_blade = (Transform)Object.Instantiate(blade.transform, dummy_spine.position, dummy_spine.rotation);
		current_blade.parent = dummy_spine;
		AttachRibbonTrail(current_blade, mytransform, meshKind);
		if (weaponKind == 1)
		{
			current_blade.position += dummy_spine.forward * 0.01f;
			current_blade2 = (Transform)Object.Instantiate(blade.transform, dummy_spine.position - dummy_spine.up * 0.03f + dummy_spine.forward * 0.04f + dummy_spine.right * 0.01f, dummy_spine.rotation);
			current_blade2.parent = dummy_spine;
			current_blade2.localRotation = Quaternion.Euler(260f, 180f, 0f);
			AttachRibbonTrail(current_blade2, sub_hand, meshKind);
		}
		if (dock == 1)
		{
			current_blade.localScale *= 0.8f;
			if (weaponKind == 1)
			{
				current_blade2.localScale *= 0.8f;
			}
		}
	}

	/// <summary>战中双武器快捷键切换：立即替换手中主武器（含双持副武器）模型并直接装配到左右手挂点。</summary>
	public void EquipInHandRuntime(int _weaponKind, int _meshKind)
	{
		if (current_blade != null)
		{
			Object.Destroy(current_blade.gameObject);
			current_blade = null;
		}
		if (current_blade2 != null)
		{
			Object.Destroy(current_blade2.gameObject);
			current_blade2 = null;
		}
		blade = Resources.Load("wp_" + _meshKind) as GameObject;
		if (blade == null)
		{
			blade = Resources.Load("wp_0") as GameObject;
		}
		if (blade == null)
		{
			return;
		}
		current_blade = (Transform)Object.Instantiate(blade.transform, mytransform.position, mytransform.rotation);
		current_blade.parent = mytransform;
		AttachRibbonTrail(current_blade, mytransform, _meshKind);
		if (_weaponKind == 1 && sub_hand != null)
		{
			current_blade2 = (Transform)Object.Instantiate(blade.transform, sub_hand.position, sub_hand.rotation);
			current_blade2.parent = sub_hand;
			AttachRibbonTrail(current_blade2, sub_hand, _meshKind);
		}
		if (dock == 1)
		{
			current_blade.localScale *= 0.8f;
			if (current_blade2 != null)
			{
				current_blade2.localScale *= 0.8f;
			}
		}
	}

	private static void AttachRibbonTrail(Transform weaponTransform, Transform handTransform, int meshKind)
	{
		if (weaponTransform == null || handTransform == null)
		{
			return;
		}
		WeaponRibbonTrail trail = weaponTransform.GetComponent<WeaponRibbonTrail>();
		if (trail == null)
		{
			trail = weaponTransform.gameObject.AddComponent<WeaponRibbonTrail>();
		}
		trail.Configure(handTransform, meshKind);
	}

	/// <summary>切换为副将出战时隐藏主角主武器，并加载或显示副将专属武器（_generalkind == 1 为双持）。</summary>
	public void GeneralWeaponOn(int _generalkind, int _weaponindex)
	{
		current_blade.gameObject.SetActive(false);
		if (current_blade2 != null)
		{
			current_blade2.gameObject.SetActive(false);
		}
		if (general_blade == null)
		{
			blade = Resources.Load("wp_general" + _weaponindex) as GameObject;
			general_blade = (Transform)Object.Instantiate(blade.transform, mytransform.position, mytransform.rotation);
			general_blade.parent = mytransform;
			if (general_blade.GetComponent<MeshFilter>() != null)
			{
				AttachRibbonTrail(general_blade, mytransform, 16);
			}
			if (_generalkind == 1)
			{
				general_blade2 = (Transform)Object.Instantiate(blade.transform, sub_hand.position, sub_hand.rotation);
				general_blade2.parent = sub_hand;
				if (general_blade2.GetComponent<MeshFilter>() != null)
				{
					AttachRibbonTrail(general_blade2, sub_hand, 16);
				}
			}
		}
		else
		{
			general_blade.gameObject.SetActive(true);
			if (_generalkind == 1)
			{
				general_blade2.gameObject.SetActive(true);
			}
		}
	}

	/// <summary>副将退场时隐藏副将武器并恢复显示主角主武器。</summary>
	public void GeneralWeaponOff()
	{
		if (general_blade != null)
		{
			general_blade.gameObject.SetActive(false);
		}
		if (general_blade2 != null)
		{
			general_blade2.gameObject.SetActive(false);
		}
		current_blade.gameObject.SetActive(true);
		if (current_blade2 != null)
		{
			current_blade2.gameObject.SetActive(true);
		}
	}

	/// <summary>锻造/展示界面按指定外观与单双持类型加载放大版（4.5 倍）预览武器。</summary>
	public void SetWeapon(int _meshkind, int _weapon_kind)
	{
		if (current_blade != null)
		{
			Object.Destroy(current_blade.gameObject);
		}
		if (current_blade2 != null)
		{
			Object.Destroy(current_blade2.gameObject);
		}
		blade = Resources.Load("wp_" + _meshkind) as GameObject;
		current_blade = (Transform)Object.Instantiate(blade.transform, dummy_spine.position, dummy_spine.rotation);
		current_blade.localScale *= 4.5f;
		current_blade.parent = dummy_spine;
		if (_weapon_kind == 1)
		{
			current_blade.position += dummy_spine.forward * 0.1f;
			current_blade2 = (Transform)Object.Instantiate(blade.transform, dummy_spine.position - dummy_spine.up * 0.18f + dummy_spine.forward * 0.26f + dummy_spine.right * 0.04f, dummy_spine.rotation);
			current_blade2.localScale *= 4.5f;
			current_blade2.parent = dummy_spine;
			current_blade2.localRotation = Quaternion.Euler(260f, 180f, 0f);
		}
	}

	/// <summary>临时将手中武器切换为技能道具（0=长矛，1=连弩），同时将主刀剑收至背部挂点。</summary>
	public void SwitchWepon(int kind, short _changespd, float _finishtime, float _showdelay)
	{
		changespd = _changespd;
		finishtime = _finishtime;
		showdelay = _showdelay;
		switch (kind)
		{
		case 0:
			// 0: 投掷长矛
			if (c_spear == null)
			{
				c_spear = (Transform)Object.Instantiate(spear, mytransform.position, mytransform.rotation);
			}
			else
			{
				c_spear.position = mytransform.position;
				c_spear.rotation = mytransform.rotation;
				c_spear.GetComponent<WeaponDrop>().DropCancel();
				c_spear.gameObject.SetActive(true);
			}
			current_weapon = c_spear;
			break;
		case 1:
			// 1: 射击连弩
			if (c_bowgun == null)
			{
				c_bowgun = (Transform)Object.Instantiate(bowgun, mytransform.position, mytransform.rotation);
			}
			else
			{
				c_bowgun.position = mytransform.position;
				c_bowgun.rotation = mytransform.rotation;
				c_bowgun.GetComponent<WeaponDrop>().DropCancel();
				c_bowgun.gameObject.SetActive(true);
			}
			current_weapon = c_bowgun;
			break;
		default:
			current_weapon = null;
			break;
		}
		if (current_weapon != null)
		{
			current_weapon.localScale = Vector3.zero;
			current_weapon.parent = mytransform;
			changestart = true;
		}
		current_blade.position = dummy_spine.position;
		current_blade.rotation = dummy_spine.rotation;
		current_blade.parent = dummy_spine;
		if (current_blade2 != null)
		{
			current_blade.position += dummy_spine.forward * 0.01f;
			current_blade2.position = dummy_spine.position - dummy_spine.up * 0.03f + dummy_spine.forward * 0.04f + dummy_spine.right * 0.01f;
			current_blade2.parent = dummy_spine;
			current_blade2.localRotation = Quaternion.Euler(260f, 180f, 0f);
		}
	}

	/// <summary>丢弃当前临时武器，并将背部主/副刀剑重新装备回双手中。</summary>
	public void ReturnBlade()
	{
		if (current_weapon != null)
		{
			current_weapon.parent = null;
			current_weapon.GetComponent<WeaponDrop>().Drop(false);
		}
		current_blade.position = mytransform.position;
		current_blade.rotation = mytransform.rotation;
		current_blade.parent = mytransform;
		if (current_blade2 != null)
		{
			current_blade2.position = sub_hand.position;
			current_blade2.rotation = sub_hand.rotation;
			current_blade2.parent = sub_hand;
		}
	}

	/// <summary>隐藏当前所有主角与副将武器渲染器（用于瞬移隐身等技能演出）。</summary>
	public void HideBlade()
	{
		current_blade.GetComponent<Renderer>().enabled = false;
		if (current_blade2 != null)
		{
			current_blade2.GetComponent<Renderer>().enabled = false;
		}
		if (general_blade != null)
		{
			general_blade.GetComponent<Renderer>().enabled = false;
		}
		if (general_blade2 != null)
		{
			general_blade2.GetComponent<Renderer>().enabled = false;
		}
	}

	/// <summary>恢复显示当前所有主角与副将武器渲染器。</summary>
	public void ShowBlade()
	{
		current_blade.GetComponent<Renderer>().enabled = true;
		if (current_blade2 != null)
		{
			current_blade2.GetComponent<Renderer>().enabled = true;
		}
		if (general_blade != null)
		{
			general_blade.GetComponent<Renderer>().enabled = true;
		}
		if (general_blade2 != null)
		{
			general_blade2.GetComponent<Renderer>().enabled = true;
		}
	}

	/// <summary>驱动临时武器延迟渐显缩放动画及持续时间到期后的自动还原主刀剑。</summary>
	private void Update()
	{
		if (changestart)
		{
			if (current_weapon.localScale.x >= 1f)
			{
				current_weapon.localScale = Vector3.one;
				changestart = false;
				showdelay = 0f;
			}
			else if (showdelay > 1f)
			{
				current_weapon.localScale += Vector3.one * changespd * Time.deltaTime;
			}
			else
			{
				showdelay += Time.deltaTime;
			}
		}
		else if (finishtime > 0f)
		{
			finishtime -= Time.deltaTime;
			if (finishtime < 0f)
			{
				ReturnBlade();
			}
		}
	}
}
