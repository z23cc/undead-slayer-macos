using UnityEngine;

/// <summary>
/// Unity 3.5 旧版粒子系统（EllipsoidParticleEmitter / MeshParticleEmitter / ParticleAnimator / ParticleRenderer）
/// 到 Unity 6 Shuriken ParticleSystem 的运行时兼容桥接组件。
/// </summary>
public class LegacyParticleEmitter : MonoBehaviour
{
	public bool emitOnStart = true;

	public float minSize = 0.1f;

	public float maxSize = 0.1f;

	public float m_minEnergy = 1f;

	public float m_maxEnergy = 1f;

	public float minEmission = 50f;

	public float maxEmission = 50f;

	public Vector3 worldVelocity;

	public Vector3 localVelocity;

	public Vector3 m_rndVelocity;

	public float emitterVelocityScale = 0.05f;

	public Vector3 tangentVelocity;

	public float angularVelocity;

	public float rndAngularVelocity;

	public bool rndRotation;

	public bool simulateInWorldspace = true;

	public bool oneShot;

	public Vector3 ellipsoid = new Vector3(0.1f, 0.1f, 0.1f);

	public float minEmitterRange;

	public Mesh emitterMesh;

	public bool doesAnimateColor;

	public Color[] colorAnimation = new Color[5]
	{
		Color.white,
		Color.white,
		Color.white,
		Color.white,
		Color.white
	};

	public float sizeGrow;

	public Vector3 force;

	public Vector3 rndForce;

	public float damping = 1f;

	public bool autodestruct;

	public Material particleMaterial;

	public int stretchParticles;

	public float lengthScale = 2f;

	public float velocityScale;

	public float maxParticleSize = 0.25f;

	public int uvTileX = 1;

	public int uvTileY = 1;

	public int uvCycles = 1;

	private ParticleSystem ps;

	private bool initialized;

	private bool isEmitting;

	public bool emit
	{
		get
		{
			EnsureSystem();
			return isEmitting;
		}
		set
		{
			EnsureSystem();
			if (ps == null)
			{
				return;
			}
			isEmitting = value;
			var emission = ps.emission;
			if (value)
			{
				emission.enabled = true;
				if (oneShot)
				{
					ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
					ps.Play(true);
				}
				else if (!ps.isPlaying)
				{
					ps.Play(true);
				}
			}
			else
			{
				emission.enabled = false;
				ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
			}
		}
	}

	public float minEnergy
	{
		get
		{
			return m_minEnergy;
		}
		set
		{
			m_minEnergy = value;
			ApplyLifetime();
		}
	}

	public float maxEnergy
	{
		get
		{
			return m_maxEnergy;
		}
		set
		{
			m_maxEnergy = value;
			ApplyLifetime();
		}
	}

	public Vector3 rndVelocity
	{
		get
		{
			return m_rndVelocity;
		}
		set
		{
			m_rndVelocity = value;
			ApplyVelocity();
		}
	}

	public void ClearParticles()
	{
		EnsureSystem();
		if (ps != null)
		{
			ps.Clear(true);
		}
	}

	private void Awake()
	{
		EnsureSystem();
	}

	private void OnEnable()
	{
		EnsureSystem();
		if (emitOnStart)
		{
			emit = true;
		}
	}

	private void EnsureSystem()
	{
		if (initialized)
		{
			return;
		}
		initialized = true;
		ps = GetComponent<ParticleSystem>();
		if (ps == null)
		{
			ps = gameObject.AddComponent<ParticleSystem>();
		}
		ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

		var main = ps.main;
		main.playOnAwake = false;
		main.loop = !oneShot;
		main.duration = Mathf.Max(0.1f, m_maxEnergy > 0f ? m_maxEnergy : 1f);
		main.startSpeed = 0f;
		main.startSize = new ParticleSystem.MinMaxCurve(Mathf.Max(0.001f, minSize), Mathf.Max(0.001f, maxSize));
		main.simulationSpace = simulateInWorldspace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
		main.stopAction = autodestruct ? ParticleSystemStopAction.Destroy : ParticleSystemStopAction.None;
		main.maxParticles = 1000;
		if (rndRotation)
		{
			main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
		}
		ApplyLifetime();

		var emission = ps.emission;
		if (oneShot)
		{
			emission.rateOverTime = 0f;
			short minC = (short)Mathf.Clamp(Mathf.RoundToInt(minEmission), 0, 1000);
			short maxC = (short)Mathf.Clamp(Mathf.RoundToInt(maxEmission), minC, 1000);
			emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, minC, maxC) });
		}
		else
		{
			emission.rateOverTime = new ParticleSystem.MinMaxCurve(Mathf.Max(0f, minEmission), Mathf.Max(0f, maxEmission));
		}
		emission.enabled = emitOnStart;

		var shape = ps.shape;
		shape.enabled = true;
		if (emitterMesh != null)
		{
			shape.shapeType = ParticleSystemShapeType.Mesh;
			shape.mesh = emitterMesh;
		}
		else
		{
			shape.shapeType = ParticleSystemShapeType.Sphere;
			shape.radius = 1f;
			shape.radiusThickness = Mathf.Clamp01(1f - minEmitterRange);
			shape.scale = new Vector3(
				Mathf.Max(0.0001f, ellipsoid.x),
				Mathf.Max(0.0001f, ellipsoid.y),
				Mathf.Max(0.0001f, ellipsoid.z)
			);
		}

		ApplyVelocity();

		if (force.sqrMagnitude > 0.0001f || rndForce.sqrMagnitude > 0.0001f)
		{
			var fol = ps.forceOverLifetime;
			fol.enabled = true;
			fol.space = ParticleSystemSimulationSpace.World;
			fol.x = new ParticleSystem.MinMaxCurve(force.x - rndForce.x, force.x + rndForce.x);
			fol.y = new ParticleSystem.MinMaxCurve(force.y - rndForce.y, force.y + rndForce.y);
			fol.z = new ParticleSystem.MinMaxCurve(force.z - rndForce.z, force.z + rndForce.z);
		}

		if (damping < 0.999f && damping > 0f)
		{
			var lvol = ps.limitVelocityOverLifetime;
			lvol.enabled = true;
			lvol.dampen = Mathf.Clamp01(1f - damping);
			lvol.limit = 0.01f;
		}

		if (doesAnimateColor && colorAnimation != null && colorAnimation.Length == 5)
		{
			var col = ps.colorOverLifetime;
			col.enabled = true;
			Gradient grad = new Gradient();
			GradientColorKey[] cKeys = new GradientColorKey[5];
			GradientAlphaKey[] aKeys = new GradientAlphaKey[5];
			for (int i = 0; i < 5; i++)
			{
				float t = i * 0.25f;
				cKeys[i] = new GradientColorKey(colorAnimation[i], t);
				aKeys[i] = new GradientAlphaKey(colorAnimation[i].a, t);
			}
			grad.SetKeys(cKeys, aKeys);
			col.color = new ParticleSystem.MinMaxGradient(grad);
		}

		if (Mathf.Abs(sizeGrow) > 0.0001f)
		{
			var sol = ps.sizeOverLifetime;
			sol.enabled = true;
			AnimationCurve curve = new AnimationCurve();
			float endScale = Mathf.Clamp(Mathf.Pow(2f, sizeGrow * Mathf.Max(0.1f, m_maxEnergy)), 0.01f, 20f);
			curve.AddKey(0f, 1f);
			curve.AddKey(1f, endScale);
			sol.size = new ParticleSystem.MinMaxCurve(1f, curve);
		}

		if (Mathf.Abs(angularVelocity) > 0.001f || Mathf.Abs(rndAngularVelocity) > 0.001f)
		{
			var rol = ps.rotationOverLifetime;
			rol.enabled = true;
			float lo = (angularVelocity - rndAngularVelocity) * Mathf.Deg2Rad;
			float hi = (angularVelocity + rndAngularVelocity) * Mathf.Deg2Rad;
			rol.z = new ParticleSystem.MinMaxCurve(lo, hi);
		}

		if (uvTileX > 1 || uvTileY > 1)
		{
			var tsa = ps.textureSheetAnimation;
			tsa.enabled = true;
			tsa.numTilesX = Mathf.Max(1, uvTileX);
			tsa.numTilesY = Mathf.Max(1, uvTileY);
			tsa.cycleCount = Mathf.Max(1, uvCycles);
		}

		var psr = ps.GetComponent<ParticleSystemRenderer>();
		if (psr != null)
		{
			if (particleMaterial != null)
			{
				psr.sharedMaterial = particleMaterial;
			}
			psr.maxParticleSize = maxParticleSize > 0f ? maxParticleSize : 0.5f;
			switch (stretchParticles)
			{
				case 3:
					psr.renderMode = ParticleSystemRenderMode.Stretch;
					psr.lengthScale = lengthScale;
					psr.velocityScale = velocityScale;
					break;
				case 4:
					psr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
					break;
				case 2:
				case 5:
					psr.renderMode = ParticleSystemRenderMode.VerticalBillboard;
					break;
				default:
					psr.renderMode = ParticleSystemRenderMode.Billboard;
					break;
			}
		}

		if (emitOnStart)
		{
			isEmitting = true;
			ps.Play(true);
		}
	}

	private void ApplyLifetime()
	{
		if (ps == null)
		{
			return;
		}
		var main = ps.main;
		float lo = Mathf.Max(0.05f, m_minEnergy);
		float hi = Mathf.Max(lo, m_maxEnergy);
		main.startLifetime = new ParticleSystem.MinMaxCurve(lo, hi);
	}

	private void ApplyVelocity()
	{
		if (ps == null)
		{
			return;
		}
		Vector3 baseVel = localVelocity;
		bool useWorld = worldVelocity.sqrMagnitude > localVelocity.sqrMagnitude;
		if (useWorld)
		{
			baseVel = worldVelocity + transform.TransformDirection(localVelocity);
		}
		if (baseVel.sqrMagnitude > 0.0001f || m_rndVelocity.sqrMagnitude > 0.0001f)
		{
			var vol = ps.velocityOverLifetime;
			vol.enabled = true;
			vol.space = useWorld ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
			vol.x = new ParticleSystem.MinMaxCurve(baseVel.x - m_rndVelocity.x, baseVel.x + m_rndVelocity.x);
			vol.y = new ParticleSystem.MinMaxCurve(baseVel.y - m_rndVelocity.y, baseVel.y + m_rndVelocity.y);
			vol.z = new ParticleSystem.MinMaxCurve(baseVel.z - m_rndVelocity.z, baseVel.z + m_rndVelocity.z);
		}
	}
}
