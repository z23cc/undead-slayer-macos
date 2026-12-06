using UnityEngine;

/// <summary>
/// 武器掉落抛物线动画控制器：激活掉落后高速自转并沿抛物线弹起落至地面，随后按 _destroy 决定定时销毁或失活回收。
/// </summary>
public class WeaponDrop : MonoBehaviour
{
	private Transform mytransform;

	private float maxy = 1.7f;

	private bool drop;

	private Vector3 rotateaxis;

	private void Awake()
	{
		mytransform = base.transform;
		rotateaxis = mytransform.right;
	}

	/// <summary>取消尚未触发的隐藏倒计时并停止掉落运动。</summary>
	public void DropCancel()
	{
		CancelInvoke("Disappear");
		drop = false;
	}

	/// <summary>开始武器掉落动画；_destroy 为 true 时 2.5 秒后销毁对象（如 Boss 掉落），否则 3.5 秒后移出画面并失活。</summary>
	public void Drop(bool _destroy)
	{
		CancelInvoke("Disappear");
		if (_destroy)
		{
			Object.Destroy(base.gameObject, 2.5f);
		}
		else
		{
			Invoke("Disappear", 3.5f);
		}
		drop = true;
		maxy = 1.7f;
	}

	private void Disappear()
	{
		mytransform.position = Vector3.one * 4f;
		base.gameObject.SetActive(false);
	}

	private void Update()
	{
		if (drop)
		{
			if (mytransform.position.y > 0f)
			{
				mytransform.Rotate(rotateaxis * Time.deltaTime * 720f);
				maxy -= 3.5f * Time.deltaTime;
				mytransform.position += Vector3.up * maxy * Time.deltaTime;
			}
			else
			{
				mytransform.position = Vector3.right * mytransform.position.x + Vector3.forward * mytransform.position.z;
				drop = false;
			}
		}
	}
}
