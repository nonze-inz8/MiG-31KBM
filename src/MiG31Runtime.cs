using System.Collections;
using System.Linq;
using UnityEngine;

namespace MiG31;

public class MiG31Runtime : MonoBehaviour
{
	public Aircraft aircraft;

	public Renderer[] skin;

	public UnitPart[] skinParts;

	public bool gameShader = true;

	private float[] lastHp;

	private float next;

	private float nextLivery;

	private Texture2D livery;

	private int curSkin = -2;

	private MaterialPropertyBlock mpb;

	private static bool logged;

	private void Start()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected Obj, but got Unknown
		mpb = new MaterialPropertyBlock();
		lastHp = new float[skin?.Length ?? 0];
		for (int i = 0; i < lastHp.Length; i++)
		{
			lastHp[i] = 100f;
		}
		if (!logged)
		{
			logged = true;
			MiG31Plugin.Log.LogInfo((object)$"MiG-31 spawned: {skin?.Length} skin renderers, parts {(aircraft != null ? aircraft.partLookup?.Count : null)}");
		}
		((MonoBehaviour)this).StartCoroutine(HangarGuard());
	}

	private IEnumerator HangarGuard()
	{
		float t0 = Time.time;
		Hangar h = null;
		while (Time.time - t0 < 5f)
		{
			try
			{
				h = (((Object)aircraft != (Object)null) ? aircraft.NetworkspawningHangar : null);
			}
			catch
			{
				h = null;
			}
			if ((Object)h != (Object)null)
			{
				break;
			}
			yield return null;
		}
		if ((Object)h == (Object)null || (Object)h.attachedUnit == (Object)null || (Object)aircraft == (Object)null)
		{
			yield break;
		}
		Collider[] mine = ((Component)aircraft).GetComponentsInChildren<Collider>(true).Where((Collider c) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Object)c != (Object)null && !c.isTrigger;
		}).ToArray();
		Collider[] theirs = ((Component)h.attachedUnit).GetComponentsInChildren<Collider>(true).Where((Collider c) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Object)c != (Object)null && !c.isTrigger;
		}).ToArray();
		Collider[] array = mine;
		foreach (Collider val in array)
		{
			Collider[] array2 = theirs;
			foreach (Collider val2 in array2)
			{
				Physics.IgnoreCollision(val, val2, true);
			}
		}
		Transform ht = ((Component)h).transform;
		while ((Object)aircraft != (Object)null && (Object)ht != (Object)null && Time.time - t0 < 240f)
		{
			Vector3 val3 = ((Component)aircraft).transform.position - ht.position;
			if (!(val3.sqrMagnitude < 6400f))
			{
				break;
			}
			yield return (object)new WaitForSeconds(0.5f);
		}
		array = mine;
		foreach (Collider val4 in array)
		{
			Collider[] array2 = theirs;
			foreach (Collider val5 in array2)
			{
				if ((Object)val4 != (Object)null && (Object)val5 != (Object)null)
				{
					Physics.IgnoreCollision(val4, val5, false);
				}
			}
		}
	}

	private int SkinIndex()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			LiveryKey networkLiveryKey = aircraft.NetworkLiveryKey;
			if ((int)networkLiveryKey.Type != 0)
			{
				return 0;
			}
			AircraftParameters aircraftParameters = aircraft.GetAircraftParameters();
			if (aircraftParameters?.liveries == null || networkLiveryKey.Index < 0 || networkLiveryKey.Index >= aircraftParameters.liveries.Count)
			{
				return 0;
			}
			string text = aircraftParameters.liveries[networkLiveryKey.Index].name ?? "";
			for (int i = 0; i < Materials.SkinLabels.Length; i++)
			{
				if (text == Materials.SkinLabels[i])
				{
					return i;
				}
			}
			return networkLiveryKey.Index % Materials.SkinNames.Length;
		}
		catch
		{
			return 0;
		}
	}

	private void Update()
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Expected Obj, but got Unknown
		if (skin == null || (Object)aircraft == (Object)null)
		{
			return;
		}
		float time = Time.time;
		if (time >= nextLivery)
		{
			nextLivery = time + 0.5f;
			int num = SkinIndex();
			if (num != curSkin)
			{
				curSkin = num;
				livery = Materials.Skin(num);
				Apply(force: true);
				return;
			}
		}
		if (!(time < next))
		{
			next = time + 0.2f;
			Apply(force: false);
		}
	}

	private void Apply(bool force)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Expected Obj, but got Unknown
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Expected Obj, but got Unknown
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Expected Obj, but got Unknown
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Expected Obj, but got Unknown
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Expected Obj, but got Unknown
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Expected Obj, but got Unknown
		for (int i = 0; i < skin.Length; i++)
		{
			Renderer val = skin[i];
			if ((Object)val == (Object)null)
			{
				continue;
			}
			float num = (((Object)skinParts[i] != (Object)null) ? skinParts[i].hitPoints : 100f);
			if (!force && Mathf.Abs(num - lastHp[i]) < 0.5f)
			{
				continue;
			}
			lastHp[i] = num;
			val.GetPropertyBlock(mpb);
			if (gameShader)
			{
				mpb.SetFloat("_HitPoints", num);
			}
			if ((Object)livery != (Object)null)
			{
				if (gameShader)
				{
					mpb.SetTexture("_Livery", (Texture)livery);
					mpb.SetTexture("_Basecolor", (Texture)livery);
				}
				else
				{
					mpb.SetTexture("_BaseMap", (Texture)livery);
				}
			}
			val.SetPropertyBlock(mpb);
		}
	}
}
