using UnityEngine;

/// <summary>
/// 重锤砸地冲击波特效与判定控制器：启用时前移 postune，随后横向扩张、纵向压缩并淡出 _TintColor；Y 缩放低于 4 时关闭碰撞，低于 1 时移出回收。
/// </summary>
public class Bullet_hammer : MonoBehaviour
{
	private Transform mytransform;

	public float postune;

	private Vector3 originScale = new Vector3(1f, 8f, 1f);

	private Vector3 growVector = new Vector3(0.8f, -2f, 0.8f);

	private Color currentColor;

	private Color transColor;

	private Color targetColor = new Color(0.5f, 0.5f, 0.5f, 0f);

	private Renderer myrenderer;

	private Collider mycollider;

	private void Awake()
	{
		mytransform = base.transform;
		myrenderer = base.GetComponent<Renderer>();
		mycollider = base.GetComponent<Collider>();
	}

	private void OnEnable()
	{
		mytransform.localScale = originScale;
		mytransform.position += mytransform.forward * postune;
		myrenderer.material.SetColor("_TintColor", Color.gray);
		mycollider.enabled = true;
	}

	private void Update()
	{
		// 按 growVector=(0.8, -2, 0.8) 横向扩散且纵向压扁，逐步关闭碰撞并失活
		mytransform.localScale += growVector * Time.deltaTime * 7f;
		if (mytransform.localScale.y < 1f)
		{
			base.gameObject.SetActive(false);
			mytransform.position = Vector3.one * 4f;
		}
		else if (mytransform.localScale.y < 4f)
		{
			mycollider.enabled = false;
		}
		currentColor = myrenderer.material.GetColor("_TintColor");
		transColor = Color.Lerp(currentColor, targetColor, Time.deltaTime * 5f);
		myrenderer.material.SetColor("_TintColor", transColor);
	}
}
