using UnityEngine;

/// <summary>
/// 蒙皮网格动态替换工具组件，将目标角色的 SkinnedMeshRenderer 网格、骨骼权重及 24 根骨骼绑定姿势同步至当前对象。
/// </summary>
public class MeshExchange : MonoBehaviour
{
	public Transform getcha;

	private SkinnedMeshRenderer myskin;

	private SkinnedMeshRenderer getskin;

	private Matrix4x4[] mybindPoses = new Matrix4x4[24];

	/// <summary>
	/// 复制目标蒙皮网格与权重，并基于当前骨架重新计算 24 根骨骼的 bindposes 矩阵。
	/// </summary>
	private void Start()
	{
		getskin = getcha.GetComponent<SkinnedMeshRenderer>();
		myskin = GetComponent<SkinnedMeshRenderer>();
		myskin.sharedMesh = getskin.sharedMesh;
		for (int i = 0; i < 24; i++)
		{
			mybindPoses[i] = myskin.bones[i].worldToLocalMatrix * getcha.localToWorldMatrix;
		}
		myskin.sharedMesh.bindposes = mybindPoses;
		myskin.sharedMesh.boneWeights = getskin.sharedMesh.boneWeights;
		Debug.Log("renderer.sharedMesh.bindposes.Length = " + myskin.sharedMesh.bindposes.Length);
		Debug.Log("renderer.bones.Length = " + myskin.bones.Length);
	}

	private void Update()
	{
	}
}
