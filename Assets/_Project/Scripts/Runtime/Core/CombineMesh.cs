using UnityEngine;

/// <summary>
/// 地表裂痕/血迹贴花网格合并组件：动态生成随机 2×2 图集象限与朝向/缩放的裂片网格，并合并到主 MeshFilter 中以合批渲染。
/// </summary>
public class CombineMesh : MonoBehaviour
{
	private MeshFilter meshFilter;

	private Transform mytransform;

	public Mesh splitmesh;

	private void Awake()
	{
		mytransform = base.transform;
		meshFilter = GetComponent<MeshFilter>();
	}

	/// <summary>在指定位置与缩放比例处生成一块随机图集象限与随机偏航角的裂片网格，并合并进当前对象的合并网格。</summary>
	public void CreatSplitMesh(Vector3 _pos, Vector3 _scale)
	{
		GameObject splitObject = new GameObject("split");
		Transform splitTransform = splitObject.transform;
		MeshFilter splitMeshFilter = splitObject.AddComponent<MeshFilter>();
		// 从 2×2 纹理图集中随机挑选一个象限 (uvColumn, uvRow ∈ {0, 1})
		int uvColumn = Random.Range(0, 2);
		int uvRow = Random.Range(0, 2);
		splitmesh.uv = new Vector2[4]
		{
			new Vector2(0f + (float)uvColumn * 0.5f, 0.5f + (float)uvRow * 0.5f),
			new Vector2(0.5f + (float)uvColumn * 0.5f, 0.5f + (float)uvRow * 0.5f),
			new Vector2(0f + (float)uvColumn * 0.5f, 0f + (float)uvRow * 0.5f),
			new Vector2(0.5f + (float)uvColumn * 0.5f, 0f + (float)uvRow * 0.5f)
		};
		splitMeshFilter.mesh = splitmesh;
		splitTransform.position = _pos;
		splitTransform.rotation = Quaternion.Euler(0f, Random.Range(0, 360), 0f);
		splitTransform.localScale = Random.Range(0.7f, 1f) * _scale;
		splitTransform.parent = mytransform;
		Merge(splitmesh, splitTransform);
	}

	/// <summary>将已有合并网格与新增子网格按世界变换矩阵合成为新 Mesh。</summary>
	public void Merge(Mesh childmesh, Transform childtransform)
	{
		Transform snapshotTransform = (Transform)Object.Instantiate(base.transform, base.transform.position, Quaternion.identity);
		CombineInstance[] combineInstances = new CombineInstance[2];
		combineInstances[0].mesh = snapshotTransform.GetComponent<MeshFilter>().mesh;
		combineInstances[1].mesh = childmesh;
		combineInstances[1].transform = childtransform.localToWorldMatrix;
		meshFilter.mesh = new Mesh();
		meshFilter.mesh.CombineMeshes(combineInstances);
		base.transform.gameObject.SetActive(true);
	}
}
