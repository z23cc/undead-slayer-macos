using System;
using UnityEngine;

/// <summary>
/// 头部注视控制器（HeadLookController）的豁免骨骼配置类，指定不随注视弯曲的关节及其补偿权重。
/// </summary>
[Serializable]
public class NonAffectedJoints
{
	public Transform joint;

	public float effect;
}
