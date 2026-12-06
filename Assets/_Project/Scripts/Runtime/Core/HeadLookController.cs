using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 角色头部/脊椎注视（Head Look IK）控制器，在动画播放后将多段骨骼链平滑朝向指定目标，并补偿不受影响关节的朝向。
/// </summary>
public class HeadLookController : MonoBehaviour
{
	public Transform rootNode;

	public BendingSegment[] segments;

	public NonAffectedJoints[] nonAffectedJoints;

	public Vector3 headLookVector = Vector3.forward;

	public Vector3 headUpVector = Vector3.up;

	public Transform target;

	public float effect = 1f;

	public bool overrideAnimation;

	/// <summary>
	/// 初始化各弯曲骨骼链的参考朝向、链长度及默认局部旋转缓存。
	/// </summary>
	private void Start()
	{
		if (rootNode == null)
		{
			rootNode = base.transform;
		}
		BendingSegment[] bendingSegments = segments;
		foreach (BendingSegment bendingSegment in bendingSegments)
		{
			Quaternion parentRotation = bendingSegment.firstTransform.parent.rotation;
			Quaternion invParentRotation = Quaternion.Inverse(parentRotation);
			bendingSegment.referenceLookDir = invParentRotation * rootNode.rotation * headLookVector.normalized;
			bendingSegment.referenceUpDir = invParentRotation * rootNode.rotation * headUpVector.normalized;
			bendingSegment.angleH = 0f;
			bendingSegment.angleV = 0f;
			bendingSegment.dirUp = bendingSegment.referenceUpDir;
			bendingSegment.chainLength = 1;
			Transform currentBone = bendingSegment.lastTransform;
			while (currentBone != bendingSegment.firstTransform && currentBone != currentBone.root)
			{
				bendingSegment.chainLength++;
				currentBone = currentBone.parent;
			}
			bendingSegment.origRotations = new Quaternion[bendingSegment.chainLength];
			currentBone = bendingSegment.lastTransform;
			for (int boneIndex = bendingSegment.chainLength - 1; boneIndex >= 0; boneIndex--)
			{
				bendingSegment.origRotations[boneIndex] = currentBone.localRotation;
				currentBone = currentBone.parent;
			}
		}
	}

	/// <summary>
	/// 在动画更新后逐段计算水平/垂直偏转角并均摊到骨骼链上，最后恢复不受影响关节（如手臂）的世界方向。
	/// </summary>
	private void LateUpdate()
	{
		if (Time.deltaTime == 0f)
		{
			return;
		}
		// 先记录不受影响关节在骨骼弯曲前指向首个子骨骼的向量
		Vector3[] savedJointDirs = new Vector3[nonAffectedJoints.Length];
		for (int i = 0; i < nonAffectedJoints.Length; i++)
		{
			{
				IEnumerator childEnumerator = nonAffectedJoints[i].joint.GetEnumerator();
				try
				{
					if (childEnumerator.MoveNext())
					{
						Transform childTransform = (Transform)childEnumerator.Current;
						savedJointDirs[i] = childTransform.position - nonAffectedJoints[i].joint.position;
					}
				}
				finally
				{
					IDisposable childDisposable = childEnumerator as IDisposable;
					if (childDisposable != null)
					{
						childDisposable.Dispose();
					}
				}
			}
		}
		BendingSegment[] bendingSegments = segments;
		foreach (BendingSegment bendingSegment in bendingSegments)
		{
			Transform currentBone = bendingSegment.lastTransform;
			if (overrideAnimation)
			{
				for (int boneIndex = bendingSegment.chainLength - 1; boneIndex >= 0; boneIndex--)
				{
					currentBone.localRotation = bendingSegment.origRotations[boneIndex];
					currentBone = currentBone.parent;
				}
			}
			Quaternion parentRotation = bendingSegment.firstTransform.parent.rotation;
			Quaternion invParentRotation = Quaternion.Inverse(parentRotation);
			Vector3 worldLookDir = (target.position - bendingSegment.lastTransform.position).normalized;
			Vector3 localLookDir = invParentRotation * worldLookDir;
			// 计算目标方向相对参考方向的水平偏转角（angleH）与俯仰角（angleV）
			float horizontalAngle = AngleAroundAxis(bendingSegment.referenceLookDir, localLookDir, bendingSegment.referenceUpDir);
			Vector3 rightOfTarget = Vector3.Cross(bendingSegment.referenceUpDir, localLookDir);
			Vector3 horizontalLookDir = localLookDir - Vector3.Project(localLookDir, bendingSegment.referenceUpDir);
			float verticalAngle = AngleAroundAxis(horizontalLookDir, localLookDir, rightOfTarget);
			// 应用阈值死区、弯曲倍率与最大弯曲角度限幅
			float excessHorizontalAngle = Mathf.Max(0f, Mathf.Abs(horizontalAngle) - bendingSegment.thresholdAngleDifference) * Mathf.Sign(horizontalAngle);
			float excessVerticalAngle = Mathf.Max(0f, Mathf.Abs(verticalAngle) - bendingSegment.thresholdAngleDifference) * Mathf.Sign(verticalAngle);
			horizontalAngle = Mathf.Max(Mathf.Abs(excessHorizontalAngle) * Mathf.Abs(bendingSegment.bendingMultiplier), Mathf.Abs(horizontalAngle) - bendingSegment.maxAngleDifference) * Mathf.Sign(horizontalAngle) * Mathf.Sign(bendingSegment.bendingMultiplier);
			verticalAngle = Mathf.Max(Mathf.Abs(excessVerticalAngle) * Mathf.Abs(bendingSegment.bendingMultiplier), Mathf.Abs(verticalAngle) - bendingSegment.maxAngleDifference) * Mathf.Sign(verticalAngle) * Mathf.Sign(bendingSegment.bendingMultiplier);
			horizontalAngle = Mathf.Clamp(horizontalAngle, 0f - bendingSegment.maxBendingAngle, bendingSegment.maxBendingAngle);
			verticalAngle = Mathf.Clamp(verticalAngle, 0f - bendingSegment.maxBendingAngle, bendingSegment.maxBendingAngle);
			Vector3 referenceRightDir = Vector3.Cross(bendingSegment.referenceUpDir, bendingSegment.referenceLookDir);
			bendingSegment.angleH = Mathf.Lerp(bendingSegment.angleH, horizontalAngle, Time.deltaTime * bendingSegment.responsiveness);
			bendingSegment.angleV = Mathf.Lerp(bendingSegment.angleV, verticalAngle, Time.deltaTime * bendingSegment.responsiveness);
			localLookDir = Quaternion.AngleAxis(bendingSegment.angleH, bendingSegment.referenceUpDir) * Quaternion.AngleAxis(bendingSegment.angleV, referenceRightDir) * bendingSegment.referenceLookDir;
			Vector3 upDir = bendingSegment.referenceUpDir;
			Vector3.OrthoNormalize(ref localLookDir, ref upDir);
			Vector3 lookDir = localLookDir;
			bendingSegment.dirUp = Vector3.Slerp(bendingSegment.dirUp, upDir, Time.deltaTime * 5f);
			Vector3.OrthoNormalize(ref lookDir, ref bendingSegment.dirUp);
			// 将总旋转增量按骨骼链节点数均分叠加到每节骨骼
			Quaternion lookRotationDelta = parentRotation * Quaternion.LookRotation(lookDir, bendingSegment.dirUp) * Quaternion.Inverse(parentRotation * Quaternion.LookRotation(bendingSegment.referenceLookDir, bendingSegment.referenceUpDir));
			Quaternion dividedRotation = Quaternion.Slerp(Quaternion.identity, lookRotationDelta, effect / (float)bendingSegment.chainLength);
			currentBone = bendingSegment.lastTransform;
			for (int k = 0; k < bendingSegment.chainLength; k++)
			{
				currentBone.rotation = dividedRotation * currentBone.rotation;
				currentBone = currentBone.parent;
			}
		}
		// 按权重将不受影响关节拉回弯曲前的世界朝向
		for (int jointIndex = 0; jointIndex < nonAffectedJoints.Length; jointIndex++)
		{
			Vector3 currentJointDir = Vector3.zero;
			{
				IEnumerator postChildEnumerator = nonAffectedJoints[jointIndex].joint.GetEnumerator();
				try
				{
					if (postChildEnumerator.MoveNext())
					{
						Transform postChildTransform = (Transform)postChildEnumerator.Current;
						currentJointDir = postChildTransform.position - nonAffectedJoints[jointIndex].joint.position;
					}
				}
				finally
				{
					IDisposable postChildDisposable = postChildEnumerator as IDisposable;
					if (postChildDisposable != null)
					{
						postChildDisposable.Dispose();
					}
				}
			}
			Vector3 toDirection = Vector3.Slerp(savedJointDirs[jointIndex], currentJointDir, nonAffectedJoints[jointIndex].effect);
			nonAffectedJoints[jointIndex].joint.rotation = Quaternion.FromToRotation(currentJointDir, toDirection) * nonAffectedJoints[jointIndex].joint.rotation;
		}
	}

	/// <summary>
	/// 计算从 dirA 到 dirB 绕指定轴 axis 投影后的有符号夹角（单位：度）。
	/// </summary>
	public static float AngleAroundAxis(Vector3 dirA, Vector3 dirB, Vector3 axis)
	{
		dirA -= Vector3.Project(dirA, axis);
		dirB -= Vector3.Project(dirB, axis);
		float angle = Vector3.Angle(dirA, dirB);
		return angle * (float)((!(Vector3.Dot(axis, Vector3.Cross(dirA, dirB)) < 0f)) ? 1 : (-1));
	}
}
