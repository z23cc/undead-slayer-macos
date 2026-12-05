using UnityEngine;

/// <summary>
/// 洞穴/关卡获得金币数量滚动展示组件：激活后高速旋转子物体金币模型，并将 TextMesh 数值以 50/秒递增至目标金币数，停留 2 秒后自动隐藏。
/// </summary>
public class CaveGetCoinNum : MonoBehaviour
{
	private Transform mytransform;

	private float imgnum;

	private int oldnum;

	private int targetcoin;

	private TextMesh tt;

	private float finishdelay;

	private void Awake()
	{
		mytransform = base.transform;
		tt = GetComponent<TextMesh>();
	}

	private void Start()
	{
		base.gameObject.SetActive(false);
		mytransform.GetChild(0).gameObject.SetActive(false);
	}

	/// <summary>激活金币获得提示并设定目标滚动数值。</summary>
	public void GetOn(int _getcoin)
	{
		base.gameObject.SetActive(true);
		targetcoin = _getcoin;
		mytransform.GetChild(0).gameObject.SetActive(true);
	}

	private void Update()
	{
		mytransform.GetChild(0).Rotate(Vector3.up * Time.deltaTime * 600f);
		if (imgnum < (float)targetcoin)
		{
			imgnum += Time.deltaTime * 50f;
		}
		else
		{
			imgnum = targetcoin;
			finishdelay += Time.deltaTime;
			if (finishdelay > 2f)
			{
				finishdelay = 0f;
				base.gameObject.SetActive(false);
				mytransform.GetChild(0).gameObject.SetActive(false);
			}
		}
		if (imgnum > (float)oldnum)
		{
			oldnum = (int)imgnum;
			tt.text = oldnum.ToString();
		}
	}
}
