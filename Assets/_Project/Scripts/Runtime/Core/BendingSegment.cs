using System;
using UnityEngine;

/// <summary>
/// 头部注视控制器（HeadLookController）的骨骼弯曲段配置类，保存起止骨骼、弯曲权重、角度限制及运行时参考方向缓存。
/// </summary>
[Serializable]
public class BendingSegment
{
	public Transform firstTransform;

	public Transform lastTransform;

	public float thresholdAngleDifference;

	public float bendingMultiplier = 0.6f;

	public float maxAngleDifference = 30f;

	public float maxBendingAngle = 80f;

	public float responsiveness = 5f;

	internal float angleH;

	internal float angleV;

	internal Vector3 dirUp;

	internal Vector3 referenceLookDir;

	internal Vector3 referenceUpDir;

	internal int chainLength;

	internal Quaternion[] origRotations;
}
