using UnityEngine;

/// <summary>
/// 通用爆炸粒子特效控制器：按贴图索引切换爆炸样式（如火焰、技能冲击、毒球），可选开启伤害碰撞体并在 0.5 秒后停发回收。
/// </summary>
public class Ef_boom : MonoBehaviour
{
	private Transform mytransform;

	private LegacyParticleEmitter myparticle;

	private Material mymaterial;

	private Collider mycollider;

	public Texture2D[] pttex = new Texture2D[3];

	private void Awake()
	{
		mytransform = base.transform;
		myparticle = base.GetComponent<LegacyParticleEmitter>();
		mymaterial = base.GetComponent<Renderer>().sharedMaterial;
		mycollider = base.GetComponent<Collider>();
	}

	/// <summary>在目标地面位置重置粒子发射器、切换爆炸贴图并按需开启碰撞体，0.5 秒后自动停止。</summary>
	public void SetTex(int _index, Vector3 _pos, bool _collider)
	{
		_pos[1] = 0.02f;
		mytransform.position = _pos;
		myparticle.emit = false;
		myparticle.ClearParticles();
		myparticle.emit = true;
		mymaterial.SetTexture("_MainTex", pttex[_index]);
		if (_collider)
		{
			mycollider.enabled = true;
		}
		Invoke("EmitStop", 0.5f);
	}

	/// <summary>延迟回调（由 Invoke 调用）：关闭粒子发射与碰撞体，并将节点移至高空待命点。</summary>
	private void EmitStop()
	{
		myparticle.emit = false;
		mycollider.enabled = false;
		mytransform.position = Vector3.up * 11f;
	}
}
