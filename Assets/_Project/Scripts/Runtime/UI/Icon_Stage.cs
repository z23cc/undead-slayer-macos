using UnityEngine;

/// <summary>
/// 大地图关卡节点图标组件，保存关卡索引、类型与玩法模式并在点击时通知 UI_map 选中该关卡。
/// </summary>
public class Icon_Stage : MonoBehaviour
{
	public int _index;

	public int _kind;

	public int _play;

	private string _name;

	private bool _isclear;

	private void Start()
	{
	}

	public void EventTex()
	{
	}

	public void ResetTex()
	{
	}

	/// <summary>
	/// 响应关卡图标点击，将关卡信息与世界坐标传递给大地图控制器。
	/// </summary>
	public void IconDown()
	{
		GameObject.FindWithTag("ui").GetComponent<UI_map>().SetStage(_index, _kind, base.transform.position, _play);
	}
}
