using UnityEngine;

/// <summary>
/// 陨石坠落技能特效：高空原型对象（y &gt; 4.6）保持隐藏，克隆实例自转下落并在触地时触发镜头震动及生成地面爆炸冲击波。
/// </summary>
public class Ef_meteo : MonoBehaviour
{
	private bool splash;

	private bool thisIsOrigin;

	public Transform meteosplash;

	private Cam_Move cachedCamMove;

	private void Start()
	{
		Renderer mr = base.GetComponent<Renderer>();
		if (base.transform.position.y > 4.6f)
		{
			thisIsOrigin = true;
			if (mr != null) mr.enabled = false;
		}
		else
		{
			if (mr != null) mr.enabled = true;
			Camera mainCam = Camera.main;
			if (mainCam != null)
			{
				mainCam.TryGetComponent<Cam_Move>(out cachedCamMove);
			}
		}
	}

	/// <summary>驱动陨石实例高速自转垂直下落，触地瞬间触发震屏并实例化 0.3 秒后销毁的地面冲击波。</summary>
	private void Update()
	{
		if (!thisIsOrigin)
		{
			if (base.transform.position.y > 0f)
			{
				base.transform.eulerAngles -= new Vector3(0f, 400f, 0f) * Time.deltaTime;
				base.transform.position += new Vector3(0f, -2.4f, 0f) * Time.deltaTime;
			}
			else if (!splash)
			{
				base.transform.localScale = Vector3.zero;
				if (cachedCamMove != null)
				{
					cachedCamMove.Hitcam();
				}
				Transform splashInstance = (Transform)Object.Instantiate(meteosplash, new Vector3(base.transform.position.x, 0.05f, base.transform.position.z), Quaternion.identity);
				Object.Destroy(splashInstance.gameObject, 0.3f);
				splash = true;
			}
		}
	}
}
