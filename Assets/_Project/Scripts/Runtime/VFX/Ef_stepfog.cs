using UnityEngine;

/// <summary>
/// 脚步/落地尘雾扩散特效：延迟 0.1 秒后显现并两段式膨胀（达目标高度 80% 后减速缓涨），同时持续淡出并在超过高度上限后重置回收。
/// </summary>
public class Ef_stepfog : MonoBehaviour
{
	public float fogheight;

	public float fogspeed;

	public int fogalpha;

	public float smoothfactor;

	public float xyratio;

	private float dt;

	private Renderer myrenderer;

	private Transform mytransform;

	private Vector3 growVector;

	private Vector3 smoothgrowVector;

	private Color currentColor;

	private Color targetColor;

	private Color transColor;

	private Vector3 originScale;

	private void Awake()
	{
		mytransform = base.transform;
		myrenderer = base.GetComponent<Renderer>();
	}

	private void Start()
	{
		originScale = mytransform.localScale;
		targetColor = new Color(0.5f, 0.5f, 0.5f, 0f);
		myrenderer.enabled = false;
		myrenderer.material.SetColor("_TintColor", Color.gray);
		growVector = new Vector3(fogspeed, fogspeed * xyratio, fogspeed);
		smoothgrowVector = new Vector3(fogspeed * smoothfactor, fogspeed * smoothfactor * 0.5f, fogspeed * smoothfactor);
		base.gameObject.SetActive(false);
	}

	/// <summary>驱动烟尘的延迟显现、透明度渐隐以及两段式缩放膨胀与归位回收。</summary>
	private void Update()
	{
		if (dt < 0.1f)
		{
			dt += Time.deltaTime;
		}
		else
		{
			myrenderer.enabled = true;
		}
		if (myrenderer.enabled)
		{
			currentColor = myrenderer.material.GetColor("_TintColor");
			transColor = Color.Lerp(currentColor, targetColor, Time.deltaTime * (float)fogalpha);
			myrenderer.material.SetColor("_TintColor", transColor);
			if (mytransform.localScale.y > fogheight)
			{
				mytransform.position = Vector3.one * 4f;
				myrenderer.enabled = false;
				base.gameObject.SetActive(false);
				dt = 0f;
				myrenderer.material.SetColor("_TintColor", Color.gray);
				mytransform.localScale = originScale;
			}
			else if (mytransform.localScale.y > fogheight * 0.8f)
			{
				mytransform.localScale += smoothgrowVector * Time.deltaTime;
			}
			else
			{
				mytransform.localScale += growVector * Time.deltaTime;
			}
		}
	}
}
