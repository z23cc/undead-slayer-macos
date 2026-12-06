using UnityEngine;

/// <summary>
/// 剧情过场（Story_2~Story_3）中骑乘状态的主角控制器，跨场景常驻并持续贴合战马脊骨位置，在战马停步后播放下马动画。
/// </summary>
public class Cha_Control_ride_cha_story1 : MonoBehaviour
{
	public Transform horseSpine;

	public Transform horse;

	private Transform mytransform;

	private Animation myanimation;

	/// <summary>
	/// 标记主角对象跨场景保留并缓存自身 Transform 与 Animation 组件。
	/// </summary>
	private void Awake()
	{
		Object.DontDestroyOnLoad(base.gameObject);
		mytransform = base.transform;
		myanimation = base.GetComponent<Animation>();
	}

	/// <summary>
	/// 以 0.7 倍速开始播放骑乘动作。
	/// </summary>
	private void Start()
	{
		myanimation["ride2"].speed = 0.7f;
		myanimation.Play("ride2");
	}

	/// <summary>
	/// 响应进入 Story_3 的勒马指令：放慢并单次播完骑乘动作，随后衔接停留在末帧的下马动作。
	/// </summary>
	public void CrynStop()
	{
		myanimation.Stop();
		myanimation["ride2"].speed = 0.16f;
		myanimation["ride2"].wrapMode = WrapMode.Once;
		myanimation.Play("ride2");
		AnimationState dismountAnimState = myanimation.PlayQueued("getoff_horse");
		dismountAnimState.wrapMode = WrapMode.ClampForever;
		dismountAnimState.speed = 0.15f;
	}

	/// <summary>
	/// 每帧将主角位置与朝向同步到战马脊骨挂点下方偏移处。
	/// </summary>
	private void Update()
	{
		mytransform.position = horseSpine.position + Vector3.up * -0.085f;
		mytransform.rotation = horse.rotation;
	}
}
