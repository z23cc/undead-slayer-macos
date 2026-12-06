using UnityEngine;

/// <summary>
/// 程序化 UI 四边形网格工厂，动态生成自定义尺寸、UV 裁剪、顶部斜切与脚本挂载的 HUD 图标与结算文字平面。
/// </summary>
public class MakeUI : MonoBehaviour
{
	public Material main_material;

	public Material mat_txtresult;

	private Transform skillicon_folder;

	public Transform peticon_folder;

	private void Start()
	{
		skillicon_folder = GameObject.FindWithTag("icon_skill").transform;
	}

	/// <summary>
	/// 动态创建一个带主图集 UV、可选顶部斜切（_skew）、球形触发器与动态挂载脚本的 UI 平面节点。
	/// </summary>
	public Transform CreatCustomPlane(Vector2 _size, float _collidersize, Vector3 _pos, Vector2 _leftbottomUV, Vector2 _rightupUV, string _name, string _scriptname, float _skew, short skillicon)
	{
		GameObject planeObject = new GameObject(_name);
		MeshFilter planeMeshFilter = planeObject.AddComponent<MeshFilter>();
		Mesh planeMesh = new Mesh();
		if (_collidersize > 0f)
		{
			SphereCollider triggerCollider = planeObject.AddComponent<SphereCollider>();
			triggerCollider.radius = _collidersize;
			triggerCollider.isTrigger = true;
		}
		planeObject.AddComponent<MeshRenderer>();
		// 顶点顺序：左上、右上（带 _skew 水平斜切）、左下、右下
		planeMesh.vertices = new Vector3[4]
		{
			new Vector3(0f - _size.x + _skew, _size.y, 0f) * 0.5f,
			new Vector3(_size.x + _skew, _size.y, 0f) * 0.5f,
			new Vector3(0f - _size.x, 0f - _size.y, 0f) * 0.5f,
			new Vector3(_size.x, 0f - _size.y, 0f) * 0.5f
		};
		planeMesh.uv = new Vector2[4]
		{
			new Vector2(_leftbottomUV.x, _rightupUV.y),
			new Vector2(_rightupUV.x, _rightupUV.y),
			new Vector2(_leftbottomUV.x, _leftbottomUV.y),
			new Vector2(_rightupUV.x, _leftbottomUV.y)
		};
		Renderer planeRenderer = planeObject.GetComponent<Renderer>();
		planeRenderer.receiveShadows = false;
		planeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		planeRenderer.sharedMaterial = main_material;
		planeMesh.triangles = new int[6] { 0, 1, 2, 2, 1, 3 };
		planeMesh.RecalculateNormals();
		planeMeshFilter.mesh = planeMesh;
		planeObject.transform.position += _pos;
		// 根据父节点类型分组：0 挂到当前 UI 根节点，1 挂到技能图标容器，2 挂到宠物图标容器
		switch (skillicon)
		{
		case 0:
			planeObject.transform.parent = base.transform;
			break;
		case 1:
			planeObject.transform.parent = skillicon_folder;
			break;
		case 2:
			planeObject.transform.parent = peticon_folder;
			break;
		}
		planeObject.layer = base.gameObject.layer;
		if (!string.IsNullOrEmpty(_scriptname))
		{
			System.Type scriptType = typeof(MakeUI).Assembly.GetType(_scriptname) ?? System.Type.GetType(_scriptname);
			if (scriptType != null)
			{
				planeObject.AddComponent(scriptType);
			}
			else
			{
				Debug.LogWarning("[MakeUI] Could not resolve script type: " + _scriptname);
			}
		}
		return planeObject.transform;
	}

	/// <summary>
	/// 动态创建一个用于结算数字/文本展示的四边平面，并挂载 Txt_result 组件。
	/// </summary>
	public Transform Creat_result(Vector2 _size, Vector3 _pos, string _name)
	{
		GameObject resultObject = new GameObject(_name);
		MeshFilter resultMeshFilter = resultObject.AddComponent<MeshFilter>();
		Mesh resultMesh = new Mesh();
		resultObject.AddComponent<MeshRenderer>();
		resultMesh.vertices = new Vector3[4]
		{
			new Vector3(0f - _size.x, _size.y, 0f) * 0.5f,
			new Vector3(_size.x, _size.y, 0f) * 0.5f,
			new Vector3(0f - _size.x, 0f - _size.y, 0f) * 0.5f,
			new Vector3(_size.x, 0f - _size.y, 0f) * 0.5f
		};
		resultMesh.uv = new Vector2[4]
		{
			Vector2.zero,
			Vector2.zero,
			Vector2.zero,
			Vector2.zero
		};
		Renderer resultRenderer = resultObject.GetComponent<Renderer>();
		resultRenderer.receiveShadows = false;
		resultRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		resultRenderer.sharedMaterial = mat_txtresult;
		resultMesh.triangles = new int[6] { 0, 1, 2, 2, 1, 3 };
		resultMesh.RecalculateNormals();
		resultMeshFilter.mesh = resultMesh;
		resultObject.transform.position += _pos;
		resultObject.transform.parent = base.transform;
		resultObject.layer = base.gameObject.layer;
		resultObject.AddComponent<Txt_result>();
		return resultObject.transform;
	}
}
