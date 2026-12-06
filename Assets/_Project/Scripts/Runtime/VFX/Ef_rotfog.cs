using UnityEngine;

/// <summary>
/// 旋转烟雾扩散特效控制器：激活后持续放大并绕 Y 轴旋转，超过目标高度一半后停止旋转并淡出，达到高度上限后自动失活。
/// </summary>
public class Ef_rotfog : MonoBehaviour
{
	private float fogheight;

	private float fogspeed;

	private int fogrotation;

	private int fogalpha;

	private float xyratio;

	private Color transColor;

	private Color targetColor;

	private Color currentColor;

	private Vector3 plusV;

	private Transform mytransform;

	private Material mymaterial;

	private void Awake()
	{
		mytransform = base.transform;
		mymaterial = base.GetComponent<Renderer>().material;
	}

	private void Start()
	{
		mytransform.localScale = Vector3.zero;
		targetColor = new Color(0.5f, 0.5f, 0.5f, 0f);
	}

	/// <summary>激活旋转烟雾并配置最大高度、膨胀速率、旋转角速度、淡出速率及纵横缩放比。</summary>
	public void RotfogOn(float limit_height, float _scale_speed, int _rot_speed, int _fogalpha, float _xyratio)
	{
		base.gameObject.SetActive(true);
		mytransform.localScale = Vector3.one * 0.3f;
		fogheight = limit_height;
		fogspeed = _scale_speed;
		fogrotation = _rot_speed;
		fogalpha = _fogalpha;
		xyratio = _xyratio;
		mymaterial.SetColor("_TintColor", Color.gray);
		plusV = new Vector3(fogspeed, fogspeed * xyratio, fogspeed);
	}

	/// <summary>前半程旋转放大，后半程持续放大并渐隐，超过目标高度后失活回收。</summary>
	private void Update()
	{
		currentColor = mymaterial.GetColor("_TintColor");
		if (mytransform.localScale.y > fogheight)
		{
			base.gameObject.SetActive(false);
		}
		else if (mytransform.localScale.y > fogheight * 0.5f)
		{
			mytransform.localScale += plusV * Time.deltaTime;
			transColor = Color.Lerp(currentColor, targetColor, Time.deltaTime * (float)fogalpha);
			mymaterial.SetColor("_TintColor", transColor);
		}
		else
		{
			mytransform.localScale += plusV * Time.deltaTime;
			mytransform.eulerAngles += Vector3.up * fogrotation * Time.deltaTime;
		}
	}
}
