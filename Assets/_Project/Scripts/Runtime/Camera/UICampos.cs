using UnityEngine;

/// <summary>
/// UI 正交相机初始化组件，启动时设置固定正交投影矩阵并从 PlayerPrefsX 恢复相机坐标。
/// </summary>
public class UICampos : MonoBehaviour
{
	private void Start()
	{
		base.GetComponent<Camera>().projectionMatrix = Matrix4x4.Ortho(-1.8f, 1.8f, -1.2f, 1.2f, 0.3f, 5f);
		base.transform.position = PlayerPrefsX.GetVector3("uiCampos");
	}

	private void Update()
	{
	}
}
