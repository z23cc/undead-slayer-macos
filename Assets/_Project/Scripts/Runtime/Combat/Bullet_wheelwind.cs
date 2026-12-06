using UnityEngine;

/// <summary>
/// 敌方旋风斩特效与判定跟随组件，持续绕 Y 轴高速旋转并在宿主怪物停止移动状态时自动隐藏。
/// </summary>
public class Bullet_wheelwind : MonoBehaviour
{
	private int monmovestat;

	private Transform mytransform;

	private Transform myparent;

	private Collider mycollider;

	private AI_Enemy01 script_mon;

	private void Awake()
	{
		mytransform = base.transform;
		myparent = mytransform.root;
	}

	private void Start()
	{
		myparent = mytransform.root;
		script_mon = myparent.GetComponent<AI_Enemy01>();
	}

	/// <summary>
	/// 高速自转并轮询宿主 AI 的移动状态，当 monmovestat 小于等于 0 时自动隐藏。
	/// </summary>
	private void Update()
	{
		mytransform.Rotate(Vector3.up * Time.deltaTime * -1000f);
		monmovestat = script_mon.monmovestat;
		if (monmovestat <= 0)
		{
			base.gameObject.SetActive(false);
		}
	}
}
