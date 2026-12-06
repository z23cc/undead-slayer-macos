using UnityEngine;

/// <summary>
/// 3D 飘字伤害数值组件，通过 TextMesh 显示伤害并在向上及指定方向减速飘移后自动隐藏回池。
/// </summary>
public class DamageNum : MonoBehaviour
{
	private Transform mytransform;

	private float finishdelay = 1f;

	private TextMesh text_mesh;

	private Vector3 dir;

	private void Awake()
	{
		mytransform = base.transform;
		text_mesh = GetComponent<TextMesh>();
		base.gameObject.SetActive(false);
	}

	/// <summary>
	/// 在受击位置上方激活并显示伤害数值，沿指定偏移方向开始飘动。
	/// </summary>
	public void TextOn(Vector3 _pos, short _damage, Vector3 _dir)
	{
		text_mesh.text = _damage.ToString();
		mytransform.position = _pos + Vector3.up * 0.2f;
		dir = _dir;
		base.gameObject.SetActive(true);
	}

	/// <summary>
	/// 随剩余时间减速向上飘移，计时归零（0.5 秒）后复位并隐藏回池。
	/// </summary>
	private void Update()
	{
		// finishdelay 从 1 递减至 0（持续 0.5 秒），同时作为速度衰减系数
		finishdelay -= Time.deltaTime * 2f;
		if (finishdelay < 0f)
		{
			finishdelay = 1f;
			base.gameObject.SetActive(false);
		}
		mytransform.position += (Vector3.up + dir) * finishdelay * Time.deltaTime * 0.3f;
	}
}
