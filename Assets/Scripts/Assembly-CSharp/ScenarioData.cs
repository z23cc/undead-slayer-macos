/// <summary>
/// 单条大地图剧情对话节点数据结构（由 Scenario.cs 拆分以规避 macOS APFS 大小写文件名冲突）。
/// </summary>
public struct scenario
{
	/// <summary>角色立绘资源名（位于 Resources/）</summary>
	public string _chaimg;

	/// <summary>立绘是否水平镜像</summary>
	public bool _mirror;

	/// <summary>立绘站位（0=左，1=右）</summary>
	public short _pos;

	/// <summary>演出特效模式（0=保持，1=切入，2=震动，3=退场，4/5=收尾结束）</summary>
	public short _showef;

	/// <summary>对应 Language_Scenario.txt_scene 的对白索引</summary>
	public short _txtidx;

	/// <summary>附加提示图编号（>1000 时加载 extraimg 图标）</summary>
	public short _extraimg;
}
