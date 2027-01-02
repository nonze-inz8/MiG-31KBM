using System;
using HarmonyLib;
using UnityEngine;

namespace MiG31.Ordnance;

public sealed class KinzhalGuidance : MonoBehaviour
{
	[SerializeField]
	public float dropDuration = 1.0f;

	[SerializeField]
	public float sprintDuration = 2.8f;

	[SerializeField]
	public float burnDuration = 26f;

	[SerializeField]
	public float armDuration = 4.5f;

	[SerializeField]
	public float sprintAccel = 32f;

	[SerializeField]
	public float accel = 58f;

	[SerializeField]
	public float diveAccel = 95f;

	[SerializeField]
	public float cruiseSpeed = 1950f;

	[SerializeField]
	public float diveSpeed = 2200f;

	[SerializeField]
	public float maxCrest = 8500f;

	[SerializeField]
	public float minCrest = 1800f;

	[SerializeField]
	public float maxFlightTime = 240f;

	[SerializeField]
	public Vector3 exhaustLocalPos = new Vector3(0f, 0f, -3.95f);

	private static readonly Action<Missile> NativeDetectCollisions =
		AccessTools.MethodDelegate<Action<Missile>>(AccessTools.Method(typeof(Missile), "DetectCollisions"));

	private static readonly AccessTools.FieldRef<MissileSeeker, Missile> SeekerMissileRef =
		AccessTools.FieldRefAccess<MissileSeeker, Missile>("missile");

	private static readonly AccessTools.FieldRef<Missile, Unit> MissileTargetRef =
		AccessTools.FieldRefAccess<Missile, Unit>("target");

	private static Texture2D _softCircleTex;
	private static Material _flameMat;
	private static Material _smokeMat;

	private Rigidbody rb;
	private float age;
	private bool arcInit;
	private bool diving;
	private bool armed;
	private bool ignited;
	private bool motorBurnedOut;
	private bool ownerIgnored;
	private GameObject _coreFlameGo;
	private GameObject _outerFlameGo;
	private Light _engineLight;
	private GlobalPosition destination;
	private float launchAlt;
	private float range;
	private float crest;
	private float travelled;
	private float speed;
	private Vector3 bearing;
	private Vector3 launchForward;
	private Vector3 prevPos;
	private GameObject _plumeRoot;
	private GameObject _smokeGo;
	private ParticleSystem _smokePs;
	private bool _smokeStarted;
	private Unit _ownerUnit;

	private static Texture2D SoftCircleTex()
	{
		if (_softCircleTex != null) return _softCircleTex;
		const int n = 64;
		_softCircleTex = new Texture2D(n, n, TextureFormat.RGBA32, false)
		{
			wrapMode = TextureWrapMode.Clamp
		};
		for (int y = 0; y < n; y++)
		{
			for (int x = 0; x < n; x++)
			{
				float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
				float a = Mathf.Clamp01(1f - d);
				a = a * a * (3f - 2f * a);
				_softCircleTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
			}
		}
		_softCircleTex.Apply();
		return _softCircleTex;
	}

	private static Material FlameMat()
	{
		if (_flameMat != null) return _flameMat;
		Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
			?? Shader.Find("Particles/Standard Unlit")
			?? Shader.Find("Sprites/Default");
		_flameMat = new Material(sh) { name = "Kinzhal_Flame" };
		var tex = SoftCircleTex();
		_flameMat.SetTexture("_BaseMap", tex);
		_flameMat.SetTexture("_MainTex", tex);
		_flameMat.SetColor("_BaseColor", Color.white);
		_flameMat.SetColor("_Color", Color.white);
		_flameMat.SetFloat("_Surface", 1f);
		_flameMat.SetFloat("_Blend", 2f);
		_flameMat.SetInt("_SrcBlend", 5);
		_flameMat.SetInt("_DstBlend", 1);
		_flameMat.SetInt("_ZWrite", 0);
		_flameMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
		_flameMat.renderQueue = 3150;
		return _flameMat;
	}

	private static Material SmokeMat()
	{
		if (_smokeMat != null) return _smokeMat;
		Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
			?? Shader.Find("Particles/Standard Unlit")
			?? Shader.Find("Sprites/Default");
		_smokeMat = new Material(sh) { name = "Kinzhal_Smoke" };
		var tex = SoftCircleTex();
		_smokeMat.SetTexture("_BaseMap", tex);
		_smokeMat.SetTexture("_MainTex", tex);
		_smokeMat.SetColor("_BaseColor", Color.white);
		_smokeMat.SetColor("_Color", Color.white);
		_smokeMat.SetFloat("_Surface", 1f);
		_smokeMat.SetFloat("_Blend", 0f);
		_smokeMat.SetInt("_SrcBlend", 5);
		_smokeMat.SetInt("_DstBlend", 10);
		_smokeMat.SetInt("_ZWrite", 0);
		_smokeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
		_smokeMat.EnableKeyword("_ALPHABLEND_ON");
		_smokeMat.renderQueue = 3100;
		return _smokeMat;
	}

	private void SpawnRocketPlume()
	{
		if (_plumeRoot != null) return;
		_plumeRoot = new GameObject("Kinzhal_Plume");
		_plumeRoot.transform.SetParent(transform, false);
		_plumeRoot.transform.localPosition = exhaustLocalPos;
		_plumeRoot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

		// 1. Hot white-yellow core flame
		var coreGo = new GameObject("CoreFlame");
		_coreFlameGo = coreGo;
		coreGo.transform.SetParent(_plumeRoot.transform, false);
		var corePs = coreGo.AddComponent<ParticleSystem>();
		var cm = corePs.main;
		cm.loop = true;
		cm.playOnAwake = false;
		cm.simulationSpace = ParticleSystemSimulationSpace.Local;
		cm.startLifetime = new ParticleSystem.MinMaxCurve(0.07f, 0.13f);
		cm.startSpeed = new ParticleSystem.MinMaxCurve(60f, 80f);
		cm.startSize = new ParticleSystem.MinMaxCurve(0.65f, 1.05f);
		cm.maxParticles = 400;
		cm.startColor = new Color(1f, 0.96f, 0.78f, 0.95f);
		var ce = corePs.emission;
		ce.rateOverTime = 240f;
		var csh = corePs.shape;
		csh.enabled = true;
		csh.shapeType = ParticleSystemShapeType.Cone;
		csh.angle = 4f;
		csh.radius = 0.22f;
		var ccol = corePs.colorOverLifetime;
		ccol.enabled = true;
		var cg = new Gradient();
		cg.colorKeys = new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.98f, 0.85f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.12f), 0.55f), new GradientColorKey(new Color(1f, 0.25f, 0.02f), 1f) };
		cg.alphaKeys = new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.55f), new GradientAlphaKey(0f, 1f) };
		ccol.color = cg;
		var csz = corePs.sizeOverLifetime;
		csz.enabled = true;
		csz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.35f));
		var cr = coreGo.GetComponent<ParticleSystemRenderer>();
		cr.sharedMaterial = FlameMat();
		cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		corePs.Play();

		// 2. Outer orange-red rocket plume
		var outerGo = new GameObject("OuterFlame");
		_outerFlameGo = outerGo;
		outerGo.transform.SetParent(_plumeRoot.transform, false);
		var outerPs = outerGo.AddComponent<ParticleSystem>();
		var om = outerPs.main;
		om.loop = true;
		om.playOnAwake = false;
		om.simulationSpace = ParticleSystemSimulationSpace.Local;
		om.startLifetime = new ParticleSystem.MinMaxCurve(0.09f, 0.16f);
		om.startSpeed = new ParticleSystem.MinMaxCurve(70f, 95f);
		om.startSize = new ParticleSystem.MinMaxCurve(0.75f, 1.25f);
		om.maxParticles = 500;
		om.startColor = new Color(1f, 0.52f, 0.08f, 0.88f);
		var oe = outerPs.emission;
		oe.rateOverTime = 240f;
		var osh = outerPs.shape;
		osh.enabled = true;
		osh.shapeType = ParticleSystemShapeType.Cone;
		osh.angle = 7f;
		osh.radius = 0.32f;
		var ocol = outerPs.colorOverLifetime;
		ocol.enabled = true;
		var og = new Gradient();
		og.colorKeys = new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.58f, 0.12f), 0f), new GradientColorKey(new Color(0.95f, 0.22f, 0.02f), 0.55f), new GradientColorKey(new Color(0.5f, 0.05f, 0f), 1f) };
		og.alphaKeys = new GradientAlphaKey[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.6f, 0.55f), new GradientAlphaKey(0f, 1f) };
		ocol.color = og;
		var osz = outerPs.sizeOverLifetime;
		osz.enabled = true;
		osz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.8f), new Keyframe(0.45f, 1.15f), new Keyframe(1f, 0.3f)));
		var or = outerGo.GetComponent<ParticleSystemRenderer>();
		or.sharedMaterial = FlameMat();
		or.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		outerPs.Play();

		// White smoke contrail removed to avoid dotted puff artifacts at hypersonic speeds;
		// keeping clean blazing core/outer rocket flame + engine glow.
		_smokeGo = null;
		_smokePs = null;

		// 4. Orange engine glow light
		var lightGo = new GameObject("EngineGlow");
		lightGo.transform.SetParent(_plumeRoot.transform, false);
		var lt = lightGo.AddComponent<Light>();
		_engineLight = lt;
		lt.type = LightType.Point;
		lt.color = new Color(1f, 0.55f, 0.18f);
		lt.intensity = 18f;
		lt.range = 40f;
	}

	private void OnEnable()
	{
		rb = GetComponent<Rigidbody>();
		age = 0f;
		arcInit = false;
		diving = false;
		armed = false;
		ignited = false;
		motorBurnedOut = false;
		_smokeStarted = false;
		ownerIgnored = false;
		_ownerUnit = null;
		launchAlt = 0f;
		range = 0f;
		crest = 0f;
		travelled = 0f;
		speed = 0f;
		bearing = Vector3.forward;
		launchForward = Vector3.zero;
		prevPos = rb != null ? rb.position : transform.position;
		var m = GetComponent<Missile>();
		if (m != null)
		{
			m.SetThrottle(0f);
			m.SetTangible(false);
			SetAllLayers(m.gameObject, PhysicsLayers.IgnoreCollisions);
		}
	}

	private void OnDisable()
	{
		if (_smokeGo != null)
		{
			var sps = _smokeGo.GetComponent<ParticleSystem>();
			if (sps != null) sps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
			_smokeGo.transform.SetParent(null, true);
			Destroy(_smokeGo, 17f);
			_smokeGo = null;
		}
		if (_plumeRoot != null)
		{
			Destroy(_plumeRoot);
			_plumeRoot = null;
		}
	}

	public static bool CalcRangePrefix(Missile __instance, ref float __result, out float noEscapeDistance)
	{
		noEscapeDistance = 0f;
		if (__instance != null && __instance.TryGetComponent<KinzhalGuidance>(out _))
		{
			noEscapeDistance = 160000f;
			__result = 220000f;
			return false;
		}
		return true;
	}

	public static bool ServerFixedUpdatePrefix(Missile __instance)
	{
		if (__instance != null && __instance.TryGetComponent<KinzhalGuidance>(out var kg))
		{
			kg.TickMissile(__instance);
			return false;
		}
		return true;
	}

	public static bool CruiseSlowChecksPrefix(OpticalSeekerCruiseMissile __instance)
	{
		if (__instance == null) return true;
		Missile m = SeekerMissileRef(__instance);
		if (m != null && m.TryGetComponent<KinzhalGuidance>(out _))
		{
			return false;
		}
		return true;
	}

	private static void SetAllLayers(GameObject go, int layer)
	{
		if (go == null) return;
		foreach (var t in go.GetComponentsInChildren<Transform>(true))
		{
			if (t != null) t.gameObject.layer = layer;
		}
	}

	private void IgnoreOwnerCollisions(Missile m)
	{
		if (m.ownerID.TryGetUnit(out var owner) && owner != null)
		{
			_ownerUnit = owner;
			ownerIgnored = true;
			var mCols = m.GetComponentsInChildren<Collider>(true);
			var oCols = owner.GetComponentsInChildren<Collider>(true);
			for (int i = 0; i < mCols.Length; i++)
			{
				var mc = mCols[i];
				if (mc == null) continue;
				for (int j = 0; j < oCols.Length; j++)
				{
					var oc = oCols[j];
					if (oc != null) Physics.IgnoreCollision(mc, oc, true);
				}
			}
		}
	}

	private static Unit ResolveTarget(Missile m)
	{
		Unit u = MissileTargetRef(m);
		if (u != null && !u.disabled) return u;
		if (m.targetID.TryGetUnit(out var r) && r != null && !r.disabled) return r;
		return null;
	}

	private static Vector3 ClosestPointOnSegment(Vector3 a, Vector3 b, Vector3 p)
	{
		Vector3 ab = b - a;
		float lenSq = ab.sqrMagnitude;
		if (lenSq < 1e-6f) return a;
		float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / lenSq);
		return a + ab * t;
	}

	private void InitArc(Missile m, Unit tgt)
	{
		arcInit = true;
		if (tgt != null)
		{
			if (m.NetworkHQ != null && m.NetworkHQ.TryGetKnownPosition(tgt, out var kp))
				destination = kp;
			else
				destination = tgt.transform.GlobalPosition();
		}
		else
		{
			Vector3 fwd = launchForward.sqrMagnitude > 0.01f
				? launchForward
				: Vector3.ProjectOnPlane(rb.linearVelocity.sqrMagnitude > 1f ? rb.linearVelocity : transform.forward, Vector3.up).normalized;
			if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
			Vector3 guessLocal = rb.position + fwd.normalized * 35000f;
			guessLocal.y = Datum.LocalSeaY;
			destination = guessLocal.ToGlobalPosition();
		}

		launchAlt = m.transform.GlobalPosition().y;
		Vector3 delta = destination - m.transform.GlobalPosition();
		Vector3 flatDelta = Vector3.ProjectOnPlane(delta, Vector3.up);
		range = Mathf.Max(600f, flatDelta.magnitude);
		bearing = flatDelta.sqrMagnitude > 1f
			? flatDelta.normalized
			: (launchForward.sqrMagnitude > 0.01f ? launchForward : Vector3.forward);
		// Altitude-adaptive loft: low/mid launches climb smoothly above launchAlt;
		// high launches (>= 11 km, e.g. 14 km) cruise nearly straight with minimal loft!
		if (launchAlt >= 11000f)
		{
			crest = Mathf.Min(1200f, range * 0.035f);
		}
		else
		{
			float altFactor = Mathf.InverseLerp(11000f, 1500f, launchAlt);
			crest = Mathf.Clamp(range * 0.22f * altFactor, minCrest * altFactor, maxCrest);
		}
		speed = Mathf.Max(150f, rb.linearVelocity.magnitude);
		prevPos = rb.position;
	}

	private Vector3 UpdateTarget(Missile m, Unit tgt)
	{
		Vector3 tgtVel = Vector3.zero;
		if (tgt != null)
		{
			if (m.NetworkHQ != null && m.NetworkHQ.TryGetKnownPosition(tgt, out var known))
				destination = known;
			else
				destination = tgt.transform.GlobalPosition();

			if (tgt.rb != null)
				tgtVel = Vector3.ClampMagnitude(tgt.rb.linearVelocity, 60f);

			Vector3 rawLocal = destination.ToLocalPosition();
			if (tgt is Ship || rawLocal.y <= Datum.LocalSeaY + 5f)
			{
				rawLocal.y += Mathf.Clamp(tgt.maxRadius * 0.12f, 2f, 5f);
				destination = rawLocal.ToGlobalPosition();
			}
		}
		return tgtVel;
	}

	public void TickMissile(Missile m)
	{
		if (m == null || m.disabled) return;
		if (rb == null) rb = m.GetComponent<Rigidbody>();
		if (rb == null) return;

		float dt = Time.fixedDeltaTime;
		age += dt;

		if (!m.LocalSim) return;

		if (!ownerIgnored) IgnoreOwnerCollisions(m);

		// Phase 0: Clean Drop / Separation (0.0s .. dropDuration)
		if (age < dropDuration)
		{
			m.SetThrottle(0f);
			if (m.IsTangible()) m.SetTangible(false);
			if (m.gameObject.layer != PhysicsLayers.IgnoreCollisions)
				SetAllLayers(m.gameObject, PhysicsLayers.IgnoreCollisions);

			if (launchForward.sqrMagnitude < 0.01f)
			{
				Vector3 f = Vector3.ProjectOnPlane(rb.linearVelocity.sqrMagnitude > 1f ? rb.linearVelocity : transform.forward, Vector3.up);
				launchForward = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
			}

			rb.useGravity = false;
			rb.angularVelocity = Vector3.zero;
			Vector3 dropVel = rb.linearVelocity + Vector3.down * (11.0f * dt);
			rb.linearVelocity = dropVel;
			if (dropVel.sqrMagnitude > 1f)
			{
				rb.MoveRotation(Quaternion.LookRotation(dropVel.normalized, Vector3.up));
			}
			prevPos = rb.position;
			return;
		}

		// Ignition at end of drop phase: spawn guaranteed procedural flame + volumetric smoke contrail + light
		if (!ignited)
		{
			ignited = true;
			m.SetThrottle(1f);
			speed = Mathf.Max(150f, rb.linearVelocity.magnitude);
			SpawnRocketPlume();
		}

		// Start contrail smoke 0.35s after ignition so it clears the MiG-31 cockpit completely
		if (!_smokeStarted && age >= dropDuration + 0.35f)
		{
			_smokeStarted = true;
			if (_smokePs != null) _smokePs.Play();
		}

		// Motor burnout: shut off flame & glow after burnDuration so Kinzhal glides ballistically
		if (ignited && !motorBurnedOut && age >= dropDuration + burnDuration)
		{
			motorBurnedOut = true;
			m.SetThrottle(0f);
			if (_coreFlameGo != null)
			{
				var ps = _coreFlameGo.GetComponent<ParticleSystem>();
				if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
			}
			if (_outerFlameGo != null)
			{
				var ps = _outerFlameGo.GetComponent<ParticleSystem>();
				if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
			}
			if (_engineLight != null) _engineLight.enabled = false;
		}

		// Delayed arming & tangibility so the missile can never hit or detonate on the launching aircraft
		if (!armed && age >= armDuration)
		{
			armed = true;
			m.Arm();
			SetAllLayers(m.gameObject, PhysicsLayers.Default);
			m.SetTangible(true);
		}

		Unit tgt = ResolveTarget(m);
		if (!arcInit) InitArc(m, tgt);
		Vector3 tgtVel = UpdateTarget(m, tgt);

		Vector3 pos = rb.position;
		Vector3 targetPos = destination.ToLocalPosition();
		Vector3 toTarget = targetPos - pos;
		float dist3D = toTarget.magnitude;
		float tti = Mathf.Clamp(dist3D / Mathf.Max(speed, 300f), 0f, 12f);
		Vector3 leadTargetPos = targetPos + tgtVel * tti;
		Vector3 toLead = leadTargetPos - pos;
		Vector3 flat = Vector3.ProjectOnPlane(toLead, Vector3.up);
		float remaining = flat.magnitude;

		// Phase 1: Heavy Level Forward Overtake Sprint (dropDuration .. dropDuration + sprintDuration)
		if (age < dropDuration + sprintDuration)
		{
			speed = Mathf.MoveTowards(speed, cruiseSpeed, sprintAccel * dt);
			Vector3 flatDir = remaining > 10f ? flat.normalized : (launchForward.sqrMagnitude > 0.01f ? launchForward : bearing);
			Vector3 curFlat = Vector3.ProjectOnPlane(rb.linearVelocity.sqrMagnitude > 1f ? rb.linearVelocity : transform.forward, Vector3.up);
			if (curFlat.sqrMagnitude < 0.01f) curFlat = flatDir;
			Vector3 nextDir = Vector3.RotateTowards(curFlat.normalized, flatDir, 0.25f * dt, 0f);
			nextDir.y = (launchAlt >= 11000f) ? 0.0f : -0.01f;
			if (nextDir.sqrMagnitude < 0.01f) nextDir = flatDir;
			nextDir.Normalize();

			Vector3 sVel = nextDir * speed;
			rb.useGravity = false;
			rb.angularVelocity = Vector3.zero;
			rb.linearVelocity = sVel;
			rb.MoveRotation(Quaternion.LookRotation(nextDir, Vector3.up));
			travelled += speed * dt;
			m.SetAimpoint(destination, tgtVel);
			prevPos = pos;
			return;
		}

		// Phase 2: Smooth Heavy Hypersonic Climb / High-Alt Cruise & Terminal Dive
		float progress = Mathf.Clamp01(travelled / range);
		float terminalDist = Mathf.Clamp(Mathf.Max(crest, launchAlt * 0.45f) * 0.85f, 1200f, range * 0.38f);
		if (remaining <= terminalDist || progress >= 0.90f) diving = true;

		float targetSpeed = diving ? diveSpeed : (motorBurnedOut ? cruiseSpeed * 0.92f : cruiseSpeed);
		float curAccel = diving ? diveAccel : (motorBurnedOut ? 14f : accel);
		speed = Mathf.MoveTowards(speed, targetSpeed, curAccel * dt);

		Vector3 desiredDir;
		if (diving)
		{
			desiredDir = toLead.sqrMagnitude > 0.01f ? toLead.normalized : transform.forward;
		}
		else
		{
			float ahead = Mathf.Min(0.92f, progress + Mathf.Clamp(speed * 0.45f / range, 0.015f, 0.12f));
			float targetAlt = destination.y;
			float baseAlt = (launchAlt >= 11000f) ? launchAlt : Mathf.Lerp(launchAlt, targetAlt, ahead * 0.55f);
			float desiredY = baseAlt + crest * Mathf.Sin(ahead * Mathf.PI);
			// Never dive below launchAlt during mid-course when launched low/medium
			if (launchAlt < 11000f && ahead < 0.72f)
				desiredY = Mathf.Max(desiredY, launchAlt - 120f);
			float vertical = desiredY - m.transform.GlobalPosition().y;
			Vector3 horizDir = remaining > 10f ? flat.normalized : bearing;
			Vector3 approach = horizDir * Mathf.Max(100f, speed * 0.45f) + Vector3.up * vertical;
			desiredDir = approach.sqrMagnitude > 0.01f ? approach.normalized : transform.forward;
		}

		Vector3 curDir = rb.linearVelocity.sqrMagnitude > 1f ? rb.linearVelocity.normalized : transform.forward;
		float maxTurnRad = (diving ? 1.6f : 0.55f) * dt;
		Vector3 nextDir2 = Vector3.RotateTowards(curDir, desiredDir, maxTurnRad, 0f).normalized;

		Vector3 velocity = nextDir2 * speed;
		rb.useGravity = false;
		rb.angularVelocity = Vector3.zero;
		rb.linearVelocity = velocity;
		Vector3 upRef = Mathf.Abs(nextDir2.y) > 0.99f ? bearing : Vector3.up;
		rb.MoveRotation(Quaternion.LookRotation(nextDir2, upRef));
		travelled += Vector3.ProjectOnPlane(velocity, Vector3.up).magnitude * dt;
		m.SetAimpoint(destination, tgtVel);

		// Phase 3: Solid-Only Collision (guarded far from owner), Tight Direct-Hit Check & Sea Impact
		bool clearOfOwner = _ownerUnit == null || Vector3.Distance(pos, _ownerUnit.transform.position) > 45f;
		if (armed && clearOfOwner)
		{
			NativeDetectCollisions?.Invoke(m);
			if (m.disabled) return;

			if (dist3D < 250f)
			{
				Vector3 segClosest = ClosestPointOnSegment(prevPos, pos, targetPos);
				float hitRad = tgt != null ? Mathf.Clamp(tgt.maxRadius * 0.60f, 6f, 18f) : 10f;
				float segDist = (segClosest - targetPos).magnitude;
				if ((tgt != null && segDist <= hitRad) || (diving && segDist <= 10f))
				{
					rb.position = segClosest;
					m.Detonate(-nextDir2, hitArmor: true, hitTerrain: false);
					return;
				}
			}

			if (pos.y <= Datum.LocalSeaY - 0.5f)
			{
				m.Detonate(Vector3.up, hitArmor: false, hitTerrain: true);
				return;
			}
		}

		if (age > maxFlightTime)
		{
			m.Detonate(-nextDir2, hitArmor: false, hitTerrain: false);
			return;
		}

		prevPos = pos;
	}
}
