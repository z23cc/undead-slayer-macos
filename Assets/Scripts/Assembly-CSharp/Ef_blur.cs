using UnityEngine;

/// <summary>
/// 残影/动态模糊 UV 滚动特效：将共享材质的 V 方向偏移从 0 匀速滚动至 -1 后复位并失活。
/// </summary>
public class Ef_blur : MonoBehaviour
{
	private Material mymat;

	private void Awake()
	{
		mymat = base.GetComponent<Renderer>().sharedMaterial;
		mymat.mainTextureOffset = Vector2.zero;
		base.gameObject.SetActive(false);
	}

	private void Update()
	{
		if (mymat.mainTextureOffset.y > -1f)
		{
			mymat.mainTextureOffset -= Vector2.up * Time.deltaTime * 2f;
			return;
		}
		mymat.mainTextureOffset = Vector2.zero;
		base.gameObject.SetActive(false);
	}
}
