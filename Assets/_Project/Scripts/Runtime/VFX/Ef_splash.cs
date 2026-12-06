using UnityEngine;

/// <summary>
/// 玩家前方的地面冲击波/火柱特效控制器：支持延迟显现、短暂伤害判定窗口及透明度渐隐回收。
/// </summary>
public class Ef_splash : MonoBehaviour
{
	public Transform rising_fire;

	private Transform cha1;

	private Transform mytransform;

	private Collider mycollider;

	private Renderer myrenderer;

	private float showtime = 1.5f;

	private float dis;

	private Color originTintcolor;

	private bool collidsionOn;

	private bool showon;

	private Color tintcolor;

	private Color transColor;

	private void Awake()
	{
		mytransform = base.transform;
		mycollider = base.GetComponent<Collider>();
		myrenderer = base.GetComponent<Renderer>();
	}

	private void Start()
	{
		cha1 = GameObject.FindWithTag("Player").transform;
		myrenderer.enabled = false;
		mycollider.enabled = false;
		originTintcolor = myrenderer.material.GetColor("_TintColor");
		base.gameObject.SetActive(false);
	}

	/// <summary>预约在延迟时间后激活地面冲击波特效。</summary>
	public void SplashOn(bool col, float _dis, float _delay)
	{
		collidsionOn = col;
		showtime = 1.5f;
		myrenderer.material.SetColor("_TintColor", originTintcolor);
		dis = _dis;
		Invoke("ShowOn", _delay);
	}

	/// <summary>立即关闭冲击波特效并取消尚未触发的延迟调用。</summary>
	public void SplashOff()
	{
		if (mycollider.enabled)
		{
			mycollider.enabled = false;
		}
		base.gameObject.SetActive(false);
		CancelInvoke("ShowOn");
	}

	/// <summary>延迟回调（由 Invoke 调用）：将冲击波定位到主角前方并开启渲染、火焰子特效与可选碰撞体。</summary>
	public void ShowOn()
	{
		base.gameObject.SetActive(true);
		rising_fire.gameObject.SetActive(true);
		myrenderer.enabled = true;
		if (collidsionOn)
		{
			mycollider.enabled = true;
		}
		mytransform.rotation = cha1.rotation;
		mytransform.position = cha1.position + Vector3.up * 0.02f + cha1.forward * dis;
		mytransform.localRotation = Quaternion.identity;
		showon = true;
	}

	/// <summary>按倒计时阶段控制碰撞窗口（前 0.2s）、淡出阶段（最后 0.5s）与结束回收。</summary>
	private void Update()
	{
		if (!showon)
		{
			return;
		}
		showtime -= Time.deltaTime;
		if (showtime > 1.3f)
		{
			return;
		}
		if (showtime > 0.5f)
		{
			if (mycollider.enabled)
			{
				mycollider.enabled = false;
			}
		}
		else if (showtime > 0f)
		{
			if (mycollider.enabled)
			{
				mycollider.enabled = false;
			}
			tintcolor = myrenderer.material.GetColor("_TintColor");
			transColor = Color.Lerp(tintcolor, Color.clear, Time.deltaTime * 14f);
			myrenderer.material.SetColor("_TintColor", transColor);
		}
		else
		{
			base.gameObject.SetActive(false);
			mytransform.position = Vector3.one * 14f;
		}
	}
}
