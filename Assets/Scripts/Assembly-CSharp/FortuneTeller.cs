using UnityEngine;

/// <summary>
/// 占卜师属性成长雷达图控制器，负责在占卜界面生成四维属性（攻击、防御、体力、暴击/概率）菱形网格并控制洗牌特效与入场滑行。
/// </summary>
public class FortuneTeller : MonoBehaviour
{
	private Transform mytransform;

	public Material main_material;

	public Transform ef_shuffle;

	private GameObject c_plane;

	private Renderer creatrender;

	private float creat_delay;

	private bool efon;

	private Vector3 targetVector;

	private void Awake()
	{
		mytransform = base.transform;
	}

	private void OnEnable()
	{
		ef_shuffle.gameObject.SetActive(true);
		targetVector = new Vector3(0f, 0.2f, 0.5f);
		mytransform.position = targetVector - Vector3.up * 2f;
		if (c_plane != null)
		{
			Object.Destroy(c_plane);
		}
		creat_delay = 0f;
		efon = false;
	}

	/// <summary>
	/// 根据四维成长权重动态构建菱形雷达图网格（上：攻击，右：防御，左：暴击/概率，下：生命），初始隐藏待 3 秒洗牌动画结束后显示。
	/// </summary>
	public void FortuneMesh(int _atk, int _def, int _hp, int _rate)
	{
		c_plane = new GameObject("fortunemesh");
		MeshFilter radarMeshFilter = c_plane.AddComponent<MeshFilter>();
		Mesh radarMesh = new Mesh();
		c_plane.AddComponent<MeshRenderer>();
		// 四顶点分别沿上(+Y)、右(+X)、左(-X)、下(-Y)按属性权重 * 0.1 延伸形成菱形
		radarMesh.vertices = new Vector3[4]
		{
			Vector3.up * _atk * 0.1f,
			Vector3.right * _def * 0.1f,
			-Vector3.right * _rate * 0.1f,
			-Vector3.up * _hp * 0.1f
		};
		radarMesh.uv = new Vector2[4]
		{
			Vector2.up,
			Vector2.one,
			Vector2.zero,
			Vector2.right
		};
		creatrender = c_plane.GetComponent<Renderer>();
		creatrender.enabled = false;
		creatrender.sharedMaterial = main_material;
		radarMesh.triangles = new int[6] { 0, 1, 2, 2, 1, 3 };
		radarMesh.RecalculateNormals();
		radarMeshFilter.mesh = radarMesh;
		c_plane.transform.position = mytransform.position + Vector3.forward * 0.1f + Vector3.up * -0.32f;
		c_plane.transform.parent = mytransform;
		c_plane.layer = mytransform.gameObject.layer;
	}

	private void Update()
	{
		// 洗牌特效持续 3 秒后关闭洗牌并显示雷达图
		if (creat_delay > 3f)
		{
			if (creatrender != null)
			{
				creatrender.enabled = true;
			}
			ef_shuffle.gameObject.SetActive(false);
			efon = true;
		}
		else if (!efon)
		{
			creat_delay += Time.deltaTime;
		}
		mytransform.position = Vector3.MoveTowards(mytransform.position, targetVector, Time.deltaTime * 5f);
	}
}
