using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using HarmonyLib;
using Mirage;
using UnityEngine;
using UnityEngine.Rendering;

namespace MiG31;

internal static class Builder
{
	internal class Made
	{
		public Pack.Obj o;

		public GameObject go;

		public MeshRenderer mr;

		public Transform attach;
	}

	internal const int F_EXT = 1;

	internal const int F_COCKPIT = 2;

	internal const int F_GLASS = 4;

	internal const int F_SCREEN = 8;

	internal const int F_CHUNK = 16;

	internal const int F_CREW = 32;

	internal const int G_LOWER = 1;

	internal const int G_STEER = 2;

	internal const int G_WHEEL = 4;

	internal const int G_HATCH = 8;

	private static readonly StringBuilder report = new StringBuilder();

	private static Sprite silhouette;

	private static bool silhouetteTried;

	internal static Vector3 OFF;

	private static Transform root;

	internal static Pack pack;

	private static readonly Dictionary<string, (int kind, float speed)> SurfKinds = new Dictionary<string, (int, float)>
	{
		["stab"] = (0, 40f),
		["canard"] = (1, 20f),
		["rudder"] = (2, 40f),
		["flaperon"] = (3, 30f),
		["slat"] = (4, 15f)
	};

	private static readonly Dictionary<string, Faction> factionMap = new Dictionary<string, Faction>();

	internal static void R(string s)
	{
		report.AppendLine(s);
	}

	internal static void FlushReport()
	{
		try
		{
			File.WriteAllText(Path.Combine(Paths.BepInExRootPath, "MiG31_report.txt"), report.ToString());
		}
		catch
		{
		}
	}

	internal static Stream Res(string name)
	{
		return Assembly.GetExecutingAssembly().GetManifestResourceStream("MiG31.res." + name) ?? throw new Exception("missing resource " + name);
	}

	internal static bool HasRes(string name)
	{
		return Assembly.GetExecutingAssembly().GetManifestResourceInfo("MiG31.res." + name) != null;
	}

	internal static byte[] ResBytes(string name)
	{
		using Stream stream = Res(name);
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		return memoryStream.ToArray();
	}

	internal static Texture2D Tex(byte[] data, bool linear, string name, bool compress = true)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected Obj, but got Unknown
		Texture2D val = new Texture2D(4, 4, (TextureFormat)4, true, linear)
		{
			name = name
		};
		if (!ImageConversion.LoadImage(val, data, false))
		{
			throw new Exception("texture decode " + name);
		}
		((Texture)val).wrapMode = (TextureWrapMode)0;
		((Texture)val).anisoLevel = 4;
		((Texture)val).filterMode = (FilterMode)2;
		if (compress && ((Texture)val).width % 4 == 0 && ((Texture)val).height % 4 == 0)
		{
			val.Compress(false);
		}
		val.Apply(false, true);
		return val;
	}

	internal static Texture2D Tex(string res, bool linear)
	{
		return Tex(ResBytes(res), linear, "mig31_" + res);
	}

	internal static Sprite Silhouette()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Expected Obj, but got Unknown
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)silhouette == (Object)null && !silhouetteTried)
		{
			silhouetteTried = true;
			try
			{
				if (HasRes("silhouette.png"))
				{
					Texture2D val = Tex(ResBytes("silhouette.png"), linear: false, "mig31_silhouette", compress: false);
					((Texture)val).wrapMode = (TextureWrapMode)1;
					((Texture)val).filterMode = (FilterMode)1;
					silhouette = Sprite.Create(val, new Rect(0f, 0f, (float)((Texture)val).width, (float)((Texture)val).height), new Vector2(0.5f, 0.5f), 100f);
					((Object)silhouette).name = "MiG31_silhouette";
				}
			}
			catch
			{
			}
		}
		return silhouette;
	}

	internal static Transform Find(string name)
	{
		if (name == "@root")
		{
			return root;
		}
		Transform[] componentsInChildren = ((Component)root).GetComponentsInChildren<Transform>(true);
		foreach (Transform val in componentsInChildren)
		{
			if (((Object)val).name == name)
			{
				return val;
			}
		}
		return null;
	}

	internal static Transform FindUnder(Transform t, string name)
	{
		Transform[] componentsInChildren = ((Component)t).GetComponentsInChildren<Transform>(true);
		foreach (Transform val in componentsInChildren)
		{
			if (((Object)val).name == name)
			{
				return val;
			}
		}
		return null;
	}

	internal static bool HasE(string name)
	{
		return pack.emps.ContainsKey(name);
	}

	internal static Vector3 E(string name)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		if (pack.emps.TryGetValue(name, out var value))
		{
			return value.pos + OFF;
		}
		throw new Exception("no empty " + name);
	}

	internal static string V(Vector3 v)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		return $"({v.x:F3},{v.y:F3},{v.z:F3})";
	}

	private static void Step(string name, Action a)
	{
		try
		{
			a();
		}
		catch (Exception arg)
		{
			R($"!! step {name} failed: {arg}");
			MiG31Plugin.Log.LogWarning((object)$"MiG-31 step {name} failed: {arg}");
		}
	}

	internal static T Get<T>(object o, string f)
	{
		return Traverse.Create(o).Field<T>(f).Value;
	}

	internal static void Set<T>(object o, string f, T v)
	{
		Traverse val = Traverse.Create(o).Field(f);
		if (val.FieldExists())
		{
			val.SetValue((object)v);
		}
	}

	internal static void Mul(object o, string f, float k)
	{
		Traverse val = Traverse.Create(o).Field(f);
		if (val.FieldExists())
		{
			val.SetValue((object)((float)val.GetValue() * k));
		}
	}

	public static void Build(Encyclopedia enc)
	{
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Expected Obj, but got Unknown
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Expected Obj, but got Unknown
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Expected Obj, but got Unknown
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_018b: Expected Obj, but got Unknown
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cb: Expected Obj, but got Unknown
		//IL_02d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02de: Expected Obj, but got Unknown
		//IL_02e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f1: Expected Obj, but got Unknown
		//IL_0303: Unknown result type (might be due to invalid IL or missing references)
		//IL_0308: Unknown result type (might be due to invalid IL or missing references)
		//IL_0320: Unknown result type (might be due to invalid IL or missing references)
		//IL_0325: Unknown result type (might be due to invalid IL or missing references)
		//IL_032c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0337: Unknown result type (might be due to invalid IL or missing references)
		//IL_0342: Unknown result type (might be due to invalid IL or missing references)
		//IL_034b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0356: Unknown result type (might be due to invalid IL or missing references)
		//IL_035b: Unknown result type (might be due to invalid IL or missing references)
		//IL_036d: Unknown result type (might be due to invalid IL or missing references)
		//IL_036f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0375: Unknown result type (might be due to invalid IL or missing references)
		//IL_037a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0389: Unknown result type (might be due to invalid IL or missing references)
		//IL_0398: Unknown result type (might be due to invalid IL or missing references)
		//IL_03aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0604: Unknown result type (might be due to invalid IL or missing references)
		//IL_0625: Unknown result type (might be due to invalid IL or missing references)
		//IL_062a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0635: Unknown result type (might be due to invalid IL or missing references)
		//IL_0640: Unknown result type (might be due to invalid IL or missing references)
		//IL_064b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0656: Unknown result type (might be due to invalid IL or missing references)
		//IL_0666: Expected Obj, but got Unknown
		//IL_0673: Unknown result type (might be due to invalid IL or missing references)
		//IL_067d: Expected Obj, but got Unknown
		//IL_06df: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e9: Expected Obj, but got Unknown
		//IL_071b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0725: Expected Obj, but got Unknown
		report.Clear();
		R(string.Format("MiG-31KBM Foxhound {0}  {1}", "1.5.5", DateTime.Now));
		AircraftDefinition donor = enc.aircraft.FirstOrDefault((AircraftDefinition a) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Object)a != (Object)null && ((UnitDefinition)a).jsonKey == "Multirole1";
		});
		if ((Object)donor == (Object)null || (Object)((UnitDefinition)donor).unitPrefab == (Object)null)
		{
			throw new Exception("KR-67 (Multirole1) not found in the encyclopedia");
		}
		if (enc.aircraft.Any((AircraftDefinition a) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Object)a != (Object)null && ((UnitDefinition)a).jsonKey == "MiG31_Foxhound";
		}))
		{
			R("already present");
			return;
		}
		MiG31Plugin.Donor = donor;
		using (Stream s = Res("mig31.bin.gz"))
		{
			pack = Pack.Load(s);
		}
		R($"mesh pack: {pack.objs.Count} objects, {pack.emps.Count} empties, {pack.hinges.Count} hinges, {pack.gauges.Count} gauges");
		GameObject val = new GameObject("MiG31_TemplateHolder");
		val.SetActive(false);
		Object.DontDestroyOnLoad((Object)val);
		((Object)val).hideFlags = (HideFlags)1;
		GameObject tpl = Object.Instantiate<GameObject>(((UnitDefinition)donor).unitPrefab, val.transform);
		((Object)tpl).name = "MiG31Foxhound";
		tpl.transform.localPosition = Vector3.zero;
		tpl.transform.localRotation = Quaternion.identity;
		tpl.transform.localScale = Vector3.one;
		root = tpl.transform;
		MiG31Plugin.Template = tpl;
		LandingGear[] gears = tpl.GetComponentsInChildren<LandingGear>(true);
		LandingGear lgL = gears.FirstOrDefault((LandingGear g) =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return CastPoint(g).position.x < -0.5f;
		});
		LandingGear lgR = gears.FirstOrDefault((LandingGear g) =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return CastPoint(g).position.x > 0.5f;
		});
		LandingGear lgF = gears.FirstOrDefault((LandingGear g) =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return CastPoint(g).position.z > 2f;
		});
		if ((Object)lgL == (Object)null || (Object)lgR == (Object)null || (Object)lgF == (Object)null)
		{
			throw new Exception("KR-67 landing gear not found");
		}
		Bounds val2 = WheelGroupBounds("L");
		float num = Travel(lgL);
		Vector3 position = CastPoint(lgL).position;
		OFF = new Vector3(0f, position.y - num - val2.min.y, position.z - val2.center.z);
		R($"KR main contact {V(position - Vector3.up * num)}  MiG-31 main wheels {V(val2.center)} r={val2.extents.y:F3}  -> model offset {V(OFF)}");
		Materials mats = Materials.Create(tpl);
		HashSet<GameObject> keepFx = CollectAfterburnerVisuals(tpl);
		HideDonorMeshes(tpl, keepFx);
		List<Made> made = BuildVisuals(tpl, mats);
		Step("gear", () =>
		{
			SetupGear(tpl, lgF, lgL, lgR, made);
		});
		Step("surfaces", () =>
		{
			SetupSurfaces(tpl, made);
		});
		Step("cockpit", () =>
		{
			SetupCockpit(tpl, made, mats);
		});
		Step("effects", () =>
		{
			SetupEffects(tpl);
		});
		Step("weapons", () =>
		{
			SetupWeapons(tpl);
		});
		Step("debris", () =>
		{
			SetupDebris(tpl, made);
		});
		Step("lod", () =>
		{
			SetupLod(tpl, made);
		});
		Step("runtime", () =>
		{
			SetupRuntime(tpl, made);
		});
		Step("flight model", () =>
		{
			SetupFlightModel(tpl, gears);
		});
		Step("canopy", () =>
		{
			SetupCanopy(tpl);
		});
		float k = Mathf.Clamp(1.2f, 0.5f, 2f);
		AircraftParameters par = Object.Instantiate<AircraftParameters>(donor.aircraftParameters);
		((Object)par).name = "MiG31_parameters";
		par.aircraftName = "MiG-31KBM Foxhound";
		par.rankRequired = 3;
		Step("parameters", () =>
		{
			SetupParameters(par, donor.aircraftParameters);
		});
		AircraftDefinition val3 = Object.Instantiate<AircraftDefinition>(donor);
		((Object)val3).name = "MiG31_Foxhound";
		((UnitDefinition)val3).jsonKey = "MiG31_Foxhound";
		((UnitDefinition)val3).WorkshopTag = "MiG-31KBM Foxhound";
		((UnitDefinition)val3).unitName = "MiG-31KBM Foxhound";
		((UnitDefinition)val3).code = "MiG-31KBM";
		((UnitDefinition)val3).description = "MiG-31KBM Foxhound (2026-27): a deep modernisation of the long-range interceptor. Uprated D-30F6M engines, Zaslon-AM AESA radar with very long detection range, new glass cockpit, reinforced airframe (5.5 g) and a centre heavy station for a hypersonic missile. Four belly stations OR the centre heavy missile, plus two pylons under each wing. Built for speed and altitude: Mach 2.8+, huge fuel load, reluctant to turn.";
		((UnitDefinition)val3).length = 22.7f;
		((UnitDefinition)val3).width = 13.5f;
		((UnitDefinition)val3).height = 6.2f;
		((UnitDefinition)val3).value = 158f;
		((UnitDefinition)val3).radarSize = 0.55f;
		((UnitDefinition)val3).armorTier = 2f;
		((UnitDefinition)val3).spawnOffset = ((UnitDefinition)donor).spawnOffset * k;
		((UnitDefinition)val3).unitPrefab = tpl;
		val3.aircraftParameters = par;
		val3.aircraftInfo = new AircraftInfo
		{
			emptyWeight = 22300f,
			maxSpeed = 3000f,
			stallSpeed = 255f,
			maneuverability = 4.5f,
			maxWeight = 46200f
		};
		((Unit)tpl.GetComponent<Aircraft>()).definition = (UnitDefinition)val3;
		NetworkIdentity component = tpl.GetComponent<NetworkIdentity>();
		component.PrefabHash = UniqueHash();
		Step("scale", () =>
		{
			ApplyScale(tpl, gears, k);
		});
		enc.aircraft.Add(val3);
		((UnitDefinition)val3).CacheMass();
		if (Encyclopedia.Lookup == null)
		{
			Encyclopedia.Lookup = new Dictionary<string, UnitDefinition>();
		}
		Encyclopedia.Lookup[((UnitDefinition)val3).jsonKey] = (UnitDefinition)val3;
		if (enc.IndexLookup == null)
		{
			enc.IndexLookup = new List<INetworkDefinition>();
		}
		((INetworkDefinition)val3).LookupIndex = enc.IndexLookup.Count;
		enc.IndexLookup.Add((INetworkDefinition)val3);
		try
		{
			AccessTools.Field(typeof(Encyclopedia), "aircraftAndVehiclesCache").SetValue(enc, null);
		}
		catch
		{
		}
		try
		{
			enc.SortByValue();
		}
		catch
		{
		}
		MiG31Plugin.Def = val3;
		R($"registered {((UnitDefinition)val3).jsonKey} prefabHash {component.PrefabHash:X8}  mass {((UnitDefinition)val3).mass:F0} kg  lookup {((INetworkDefinition)val3).LookupIndex}  scale {k}");
	}

	private static Transform CastPoint(LandingGear g)
	{
		return Get<Transform>(g, "castPoint");
	}

	private static float Travel(LandingGear g)
	{
		return Get<float>(g, "suspensionTravel");
	}

	private static Bounds WheelGroupBounds(string grp)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		Bounds result = default;
		bool flag = false;
		foreach (Pack.Obj obj in pack.objs)
		{
			if (obj.kind == 2 && obj.grp == grp && (obj.gflags & 4) != 0)
			{
				if (!flag)
				{
					result = obj.bounds;
					flag = true;
				}
				else
				{
					result.Encapsulate(obj.bounds);
				}
			}
		}
		if (!flag)
		{
			throw new Exception("no wheels in group " + grp);
		}
		return result;
	}

	private static int UniqueHash()
	{
		HashSet<int> hashSet = new HashSet<int>();
		NetworkIdentity[] array = Resources.FindObjectsOfTypeAll<NetworkIdentity>();
		foreach (NetworkIdentity val in array)
		{
			if ((Object)(object)val != (Object)null)
			{
				hashSet.Add(val.PrefabHash);
			}
		}
		uint num = 2166136261u;
		string text = "MiG31_Foxhound/NuclearOption";
		foreach (char c in text)
		{
			num ^= c;
			num *= 16777619;
		}
		int j = (int)(num & 0x7FFFFFFF);
		if (j == 0)
		{
			j = 1;
		}
		for (; hashSet.Contains(j); j++)
		{
		}
		return j;
	}

	private static HashSet<GameObject> CollectAfterburnerVisuals(GameObject tpl)
	{
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Expected Obj, but got Unknown
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Expected Obj, but got Unknown
		HashSet<GameObject> hashSet = new HashSet<GameObject>();
		JetNozzle[] componentsInChildren = tpl.GetComponentsInChildren<JetNozzle>(true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			if (!(Traverse.Create((object)componentsInChildren[i]).Field("afterburners").GetValue() is Array array))
			{
				continue;
			}
			foreach (object item in array)
			{
				Traverse val = Traverse.Create(item);
				Renderer value = val.Field("flameRenderer").GetValue<Renderer>();
				Renderer value2 = val.Field("nozzleGlowRenderer").GetValue<Renderer>();
				if ((Object)value != (Object)null)
				{
					hashSet.Add(((Component)value).gameObject);
				}
				if ((Object)value2 != (Object)null)
				{
					hashSet.Add(((Component)value2).gameObject);
				}
			}
		}
		return hashSet;
	}

	private static void HideDonorMeshes(GameObject tpl, HashSet<GameObject> keepFx)
	{
		int num = 0;
		Transform transform = ((Component)tpl.GetComponent<Aircraft>().pilots[0]).transform;
		MeshFilter[] componentsInChildren = tpl.GetComponentsInChildren<MeshFilter>(true);
		foreach (MeshFilter val in componentsInChildren)
		{
			if (!keepFx.Contains(((Component)val).gameObject))
			{
				val.sharedMesh = null;
				num++;
			}
		}
		SkinnedMeshRenderer[] componentsInChildren2 = tpl.GetComponentsInChildren<SkinnedMeshRenderer>(true);
		foreach (SkinnedMeshRenderer val2 in componentsInChildren2)
		{
			if (!((Component)val2).transform.IsChildOf(transform))
			{
				val2.sharedMesh = null;
				num++;
			}
		}
		R($"hid {num} KR-67 meshes (kept {keepFx.Count} afterburner visuals)");
	}

	private static List<Made> BuildVisuals(GameObject tpl, Materials mats)
	{
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Expected Obj, but got Unknown
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Expected Obj, but got Unknown
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e9: Expected Obj, but got Unknown
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Unknown result type (might be due to invalid IL or missing references)
		List<Made> list = new List<Made>();
		int num = 0;
		foreach (Pack.Obj obj in pack.objs)
		{
			Transform val = Find(obj.attach);
			if ((Object)val == (Object)null)
			{
				R("!! missing attach " + obj.attach + " for " + obj.name);
				val = root;
			}
			Mesh val2 = new Mesh
			{
				name = obj.name
			};
			if (obj.v.Length > 65000)
			{
				val2.indexFormat = (IndexFormat)1;
			}
			val2.vertices = obj.v;
			val2.normals = obj.n;
			val2.uv = obj.uv;
			val2.uv2 = obj.uv;
			Color32[] array = new Color32[obj.v.Length];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
			}
			val2.colors32 = array;
			val2.subMeshCount = obj.idx.Length;
			for (int j = 0; j < obj.idx.Length; j++)
			{
				val2.SetTriangles(obj.idx[j], j, false);
				num += obj.idx[j].Length / 3;
			}
			val2.RecalculateBounds();
			if (obj.mats.Any((int m) => m != 8 && m != 9 && m != 10))
			{
				val2.RecalculateTangents();
			}
			GameObject val3 = new GameObject("MiG31_" + obj.name.Replace("MiG31_", ""));
			val3.layer = 14;
			val3.transform.SetParent((obj.kind == 2) ? root : val, false);
			val3.transform.position = OFF;
			val3.transform.rotation = Quaternion.identity;
			val3.AddComponent<MeshFilter>().sharedMesh = val2;
			MeshRenderer val4 = val3.AddComponent<MeshRenderer>();
			bool cabinFrame = obj.name == "MiG31_Frame_Inner" || obj.name.Contains("Cockpit") || obj.name.Contains("Canopy") || (obj.name.Contains("Part_Nose") && !obj.name.EndsWith("_IN"));
			((Renderer)val4).sharedMaterials = obj.mats.Select((int m) => mats.Get((cabinFrame && m == 2) ? 12 : m)).ToArray();
			bool flag = (obj.flags & 4) != 0 || obj.mats.All((int m) => m == 8 || m == 9);
			((Renderer)val4).shadowCastingMode = (ShadowCastingMode)((!flag && (obj.flags & 8) == 0) ? 1 : 0);
			((Renderer)val4).receiveShadows = !flag;
			list.Add(new Made
			{
				o = obj,
				go = val3,
				mr = val4,
				attach = val
			});
		}
		R($"built {list.Count} MiG-31 objects, {num} triangles");
		return list;
	}

	private static void SetupGear(GameObject tpl, LandingGear lgF, LandingGear lgL, LandingGear lgR, List<Made> made)
	{
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Expected Obj, but got Unknown
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Expected Obj, but got Unknown
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0200: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_030e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0359: Unknown result type (might be due to invalid IL or missing references)
		//IL_035e: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_048b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0496: Expected Obj, but got Unknown
		//IL_04cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0534: Unknown result type (might be due to invalid IL or missing references)
		//IL_0548: Unknown result type (might be due to invalid IL or missing references)
		//IL_054d: Unknown result type (might be due to invalid IL or missing references)
		(string, LandingGear)[] array = new (string, LandingGear)[3]
		{
			("F", lgF),
			("L", lgL),
			("R", lgR)
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, LandingGear) tuple = array[i];
			string grp = tuple.Item1;
			LandingGear item = tuple.Item2;
			Bounds val = WheelGroupBounds(grp);
			Transform val2 = CastPoint(item);
			float num = Travel(item);
			Vector3 val3 = new Vector3(val.center.x, val.min.y, val.center.z) + OFF;
			Vector3 val4 = val2.position - Vector3.up * num;
			Vector3 val5 = val3 - val4;
			Transform val6 = Get<Transform>(item, "gearHinge");
			val6.position += val5;
			Set(item, "wheelRadius", val.extents.y);
			R($"gear {grp}: castPoint {V(val2.position)} moved {V(val5)}  wheel radius {val.extents.y:F3}");
			Transform parent = val6.parent;
			while ((Object)parent != (Object)null && (Object)((Component)parent).GetComponent<UnitPart>() == (Object)null)
			{
				parent = parent.parent;
			}
			Transform transform = new GameObject("MiG31_gear_" + grp).transform;
			transform.SetParent(parent ?? root, false);
			transform.position = OFF;
			transform.rotation = Quaternion.identity;
			MiG31Gear miG31Gear = tpl.AddComponent<MiG31Gear>();
			miG31Gear.gear = item;
			miG31Gear.aircraft = tpl.GetComponent<Aircraft>();
			miG31Gear.radius = val.extents.y;
			miG31Gear.frames = pack.frames;
			miG31Gear.doorCloseDur = 2.2f;
			miG31Gear.doorOpenDur = 1f;
			List<Made> list = made.Where((Made m) => m.o.kind == 2 && m.o.grp == grp).ToList();
			int num2 = pack.frames.Length;
			miG31Gear.parts = new Transform[list.Count];
			miG31Gear.flags = new int[list.Count];
			miG31Gear.sPos = new Vector3[list.Count * num2];
			miG31Gear.sRot = new Quaternion[list.Count * num2];
			miG31Gear.centers = new Vector3[list.Count];
			for (int num3 = 0; num3 < list.Count; num3++)
			{
				Made made2 = list[num3];
				made2.go.transform.SetParent(transform, false);
				made2.go.transform.localPosition = Vector3.zero;
				made2.go.transform.localRotation = Quaternion.identity;
				miG31Gear.parts[num3] = made2.go.transform;
				miG31Gear.flags[num3] = made2.o.gflags;
				miG31Gear.centers[num3] = made2.o.bounds.center;
				Array.Copy(made2.o.sPos, 0, miG31Gear.sPos, num3 * num2, num2);
				Array.Copy(made2.o.sRot, 0, miG31Gear.sRot, num3 * num2, num2);
			}
			Made made3 = list.FirstOrDefault((Made m) => m.o.name.EndsWith("_02") && (m.o.gflags & 1) != 0);
			miG31Gear.steerPivot = ((made3 != null) ? made3.o.bounds.center : val.center);
			miG31Gear.doorMap = BuildDoorMap(miG31Gear, num2);
			R($"   {list.Count} pieces under {((Object)transform.parent).name}");
			if (grp == "F")
			{
				Transform val7 = FindUnder(root, "gearLight_F_effects");
				Made made4 = list.FirstOrDefault((Made m) => m.o.name == "MiG31_Gear_F_cylinder_011");
				if ((Object)val7 != (Object)null && made4 != null && HasE("Light_Landing_Gear_F"))
				{
					val7.SetParent(made4.go.transform, true);
					AimGearLight(val7, E("Light_Landing_Gear_F") - new Vector3(0f, 0f, 0.12f));
					R("   landing light in right nose lens");
					Transform transform2 = Object.Instantiate<GameObject>(((Component)val7).gameObject, val7.parent).transform;
					((Object)transform2).name = "gearLight_F_effects_2";
					AimGearLight(transform2, E(HasE("Light_Taxi_Gear_F") ? "Light_Taxi_Gear_F" : "Light_Landing_Gear_F") - new Vector3(0f, 0f, 0.12f));
					R("   taxi light in left nose lens");
				}
			}
		}
	}

	private static void AimGearLight(Transform eff, Vector3 at)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		Quaternion rotation = Quaternion.Euler(9f, 0f, 0f);
		eff.position = at + new Vector3(0f, 0f, 0.12f);
		eff.rotation = rotation;
		Light[] componentsInChildren = ((Component)eff).GetComponentsInChildren<Light>(true);
		foreach (Light val in componentsInChildren)
		{
			((Component)val).transform.rotation = rotation;
			if ((int)val.type == 0)
			{
				val.spotAngle = Mathf.Clamp(val.spotAngle, 28f, 42f);
				val.range = Mathf.Min((val.range <= 0f) ? 90f : val.range, 110f);
				val.intensity *= 0.5f;
			}
		}
	}

	private static float[] BuildDoorMap(MiG31Gear drv, int nf)
	{
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		float num = ((drv.frames.Length > 1) ? (drv.frames[1] - drv.frames[0]) : 3f);
		int num2 = Mathf.Clamp(Mathf.RoundToInt(123f / num), 0, nf - 2);
		int num3 = drv.parts.Length;
		float[] array = new float[nf];
		for (int i = num2 + 1; i < nf; i++)
		{
			float num4 = 0f;
			for (int j = 0; j < num3; j++)
			{
				float num5 = num4;
				Vector3 val = drv.sPos[j * nf + i] - drv.sPos[j * nf + i - 1];
				num4 = num5 + val.magnitude;
			}
			array[i] = array[i - 1] + num4;
		}
		float num6 = array[nf - 1];
		float[] array2 = new float[33];
		for (int k = 0; k < 33; k++)
		{
			float num7 = num6 * (float)k / 32f;
			if (num6 < 0.0001f)
			{
				array2[k] = Mathf.Lerp(123f, 180f, (float)k / 32f);
				continue;
			}
			int l;
			for (l = num2; l < nf - 1 && array[l + 1] < num7; l++)
			{
			}
			float num8 = array[l + 1] - array[l];
			float num9 = ((num8 > 1E-06f) ? ((num7 - array[l]) / num8) : 0f);
			array2[k] = ((float)l + num9) * num;
		}
		array2[0] = 123f;
		array2[32] = 180f;
		return array2;
	}

	private static void SetupSurfaces(GameObject tpl, List<Made> made)
	{
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		MiG31Surfaces miG31Surfaces = tpl.AddComponent<MiG31Surfaces>();
		miG31Surfaces.aircraft = tpl.GetComponent<Aircraft>();
		List<Transform> list = new List<Transform>();
		List<int> list2 = new List<int>();
		List<float> list3 = new List<float>();
		List<float> list4 = new List<float>();
		List<UnitPart> list5 = new List<UnitPart>();
		foreach (IGrouping<string, Made> item in from m in made
			where m.o.kind == 1
			group m by m.o.surf)
		{
			string key = item.Key;
			if (!pack.hinges.TryGetValue(key, out (Vector3, Vector3) value))
			{
				R("!! no hinge " + key);
				continue;
			}
			(int, float) tuple = SurfKinds[key.Substring(0, key.Length - 2)];
			Vector3 val = value.Item2.normalized;
			if (tuple.Item1 == 2)
			{
				if (val.y < 0f)
				{
					val = -val;
				}
			}
			else if (val.x < 0f)
			{
				val = -val;
			}
			Vector3 val2 = Vector3.ProjectOnPlane(Vector3.forward, val);
			Vector3 normalized = val2.normalized;
			Vector3 val3 = Vector3.Cross(normalized, val);
			Transform attach = item.First().attach;
			Transform transform = new GameObject("MiG31_pivot_" + key).transform;
			transform.SetParent(attach, false);
			transform.position = value.Item1 + OFF;
			transform.rotation = Quaternion.LookRotation(normalized, val3);
			foreach (Made item2 in item)
			{
				item2.go.transform.SetParent(transform, true);
			}
			list.Add(transform);
			list2.Add(tuple.Item1);
			list3.Add(key.EndsWith("_L") ? (-1f) : 1f);
			list4.Add(tuple.Item2);
			list5.Add(((Component)attach).GetComponentInParent<UnitPart>(true));
		}
		miG31Surfaces.pivots = list.ToArray();
		miG31Surfaces.kinds = list2.ToArray();
		miG31Surfaces.sides = list3.ToArray();
		miG31Surfaces.speeds = list4.ToArray();
		miG31Surfaces.parts = list5.ToArray();
		miG31Surfaces.rest = list.Select((Transform p) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return p.localRotation;
		}).ToArray();
		R($"{list.Count} control surfaces");
	}

	private static void SetupCockpit(GameObject tpl, List<Made> made, Materials mats)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Expected Obj, but got Unknown
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Expected Obj, but got Unknown
		//IL_03b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bd: Expected Obj, but got Unknown
		//IL_046c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0477: Expected Obj, but got Unknown
		//IL_048a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0495: Expected Obj, but got Unknown
		//IL_04a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b3: Expected Obj, but got Unknown
		//IL_04c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d1: Expected Obj, but got Unknown
		//IL_05c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cd: Expected Obj, but got Unknown
		//IL_0684: Unknown result type (might be due to invalid IL or missing references)
		//IL_0696: Unknown result type (might be due to invalid IL or missing references)
		//IL_069d: Unknown result type (might be due to invalid IL or missing references)
		//IL_06a2: Unknown result type (might be due to invalid IL or missing references)
		Aircraft component = tpl.GetComponent<Aircraft>();
		Transform transform = ((Component)component.pilots[0]).transform;
		Transform cockpitViewPoint = ((Unit)component).cockpitViewPoint;
		Vector3 eye = E("Eye_Pilot") + new Vector3(0f, -0.05f, 0f);
		Vector3 val = eye - cockpitViewPoint.position;
		transform.position += val;
		R("pilot moved " + V(val) + "  eye " + V(cockpitViewPoint.position));
		Transform cockpitPart = Find("cockpit");
		MiG31Cockpit ck = tpl.AddComponent<MiG31Cockpit>();
		ck.aircraft = component;
		ck.kr = tpl.GetComponentInChildren<Cockpit>(true);
		ck.pilotBones = ArmBones(transform);
		Transform val2 = ((IEnumerable)transform).Cast<Transform>().FirstOrDefault((Transform c) =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Expected Obj, but got Unknown
			return (Object)((Component)c).GetComponent<Animator>() != (Object)null;
		});
		if ((Object)val2 != (Object)null)
		{
			GameObject val3 = Object.Instantiate<GameObject>(((Component)val2).gameObject, transform.parent);
			((Object)val3).name = "MiG31_navigator";
			val3.transform.position = val2.position + (E("Eye_Navigator") - E("Eye_Pilot"));
			val3.transform.rotation = val2.rotation;
			Collider[] componentsInChildren = val3.GetComponentsInChildren<Collider>(true);
			for (int num = 0; num < componentsInChildren.Length; num++)
			{
				Object.DestroyImmediate((Object)componentsInChildren[num]);
			}
			ck.navigator = val3;
			ck.navBones = ArmBones(val3.transform);
			R("navigator figure added");
		}
		ck.stickP = Pivot("Pilot", "Stick");
		ck.stickN = Pivot("Navigator", "Stick");
		ck.thrP = Pivot("Pilot", "Throttle");
		ck.thrN = Pivot("Navigator", "Throttle");
		ck.gripStickP = (((Object)(object)ck.stickP != (Object)null) ? ck.stickP.GetChild(ck.stickP.childCount - 1) : null);
		ck.gripStickN = (((Object)(object)ck.stickN != (Object)null) ? ck.stickN.GetChild(ck.stickN.childCount - 1) : null);
		ck.gripThrP = (((Object)(object)ck.thrP != (Object)null) ? ck.thrP.GetChild(ck.thrP.childCount - 1) : null);
		ck.gripThrN = (((Object)(object)ck.thrN != (Object)null) ? ck.thrN.GetChild(ck.thrN.childCount - 1) : null);
		Transform[] array = new Transform[4] { ck.gripStickP, ck.gripStickN, ck.gripThrP, ck.gripThrN };
		foreach (Transform val4 in array)
		{
			if ((Object)val4 != (Object)null && !((Object)val4).name.StartsWith("MiG31_grip"))
			{
				R("!! grip order " + ((Object)val4).name);
			}
		}
		ck.crew = (from m in made
			where (m.o.flags & 0x20) != 0 && m.o.name.Contains("Seat")
			select m.go).ToArray();
		R($"controls: stickP {(Object)ck.stickP != (Object)null} stickN {(Object)ck.stickN != (Object)null} thrP {(Object)ck.thrP != (Object)null} thrN {(Object)ck.thrN != (Object)null}  seats {ck.crew.Length}");
		Step("gauges", () =>
		{
			BuildGauges(ck, cockpitPart, mats);
		});
		Step("hud", () =>
		{
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			BuildHud(ck, cockpitPart, mats, eye);
		});
		string[] array2 = new string[10] { "MFD_Pilot_Left", "MFD_Pilot_Right", "MFD_Nav_Left", "MFD_Nav_Center", "MFD_Nav_Right", "MFD_Console_Pilot", "MFD_Console_Navigator", "Display_ADI", "Display_Pilot_Strip", "MFD_Console_Pilot_Right" };
		ck.screenNames = array2;
		ck.screens = array2.Select((string n) => made.FirstOrDefault((Made m) => m.o.name == n)?.mr).ToArray();
		for (int num3 = 0; num3 < ck.screens.Length; num3++)
		{
			if ((Object)ck.screens[num3] != (Object)null)
			{
				((Renderer)ck.screens[num3]).sharedMaterial = mats.Screen(array2[num3]);
				Pack.Obj obj = pack.Get(array2[num3]);
				float num4;
				if (array2[num3].StartsWith("MFD_Console"))
				{
					num4 = 0.0045f;
				}
				else if (array2[num3].StartsWith("MFD_"))
				{
					num4 = 0.0062f;
				}
				else
				{
					num4 = ((array2[num3] == "Display_ADI") ? 0.003f : 0f);
				}
				if (obj != null && obj.n.Length != 0 && num4 > 0f)
				{
					Transform transform2 = ((Component)ck.screens[num3]).transform;
					transform2.position += obj.n[0].normalized * num4;
				}
			}
		}
		R($"screens: {ck.screens.Count((MeshRenderer s) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Object)s != (Object)null;
		})}/{array2.Length}");
		Transform Pivot(string who, string what)
		{
			//IL_006e: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
			//IL_0111: Unknown result type (might be due to invalid IL or missing references)
			Made made2 = made.FirstOrDefault((Made m) => m.o.name == "MiG31_" + what + "_" + who);
			if (made2 == null || !HasE("Pivot_" + what + "_" + who))
			{
				return null;
			}
			Transform transform3 = new GameObject("MiG31_pivot_" + what + "_" + who).transform;
			transform3.SetParent(cockpitPart, false);
			transform3.position = E("Pivot_" + what + "_" + who);
			transform3.rotation = Quaternion.identity;
			made2.go.transform.SetParent(transform3, true);
			Transform transform4 = new GameObject("MiG31_grip_" + what + "_" + who).transform;
			transform4.SetParent(transform3, false);
			transform4.position = E("Grip_" + what + "_" + who);
			return transform3;
		}
	}

	private static Transform[] ArmBones(Transform figure)
	{
		return new string[8] { "upperarm_R", "forearm_R", "hand_R", "upperarm_L", "forearm_L", "hand_L", "hand_R_end", "hand_L_end" }.Select((string x) => FindUnder(figure, x)).ToArray();
	}

	private static void BuildHud(MiG31Cockpit ck, Transform cockpitPart, Materials mats, Vector3 eye)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Expected Obj, but got Unknown
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_0281: Unknown result type (might be due to invalid IL or missing references)
		//IL_0286: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c4: Expected Obj, but got Unknown
		//IL_02cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0307: Unknown result type (might be due to invalid IL or missing references)
		//IL_030d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0314: Unknown result type (might be due to invalid IL or missing references)
		//IL_0319: Unknown result type (might be due to invalid IL or missing references)
		//IL_031f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0326: Unknown result type (might be due to invalid IL or missing references)
		//IL_032b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0330: Unknown result type (might be due to invalid IL or missing references)
		//IL_0332: Unknown result type (might be due to invalid IL or missing references)
		//IL_0337: Unknown result type (might be due to invalid IL or missing references)
		//IL_033f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0345: Unknown result type (might be due to invalid IL or missing references)
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0351: Unknown result type (might be due to invalid IL or missing references)
		//IL_0357: Unknown result type (might be due to invalid IL or missing references)
		//IL_035e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0363: Unknown result type (might be due to invalid IL or missing references)
		//IL_0368: Unknown result type (might be due to invalid IL or missing references)
		//IL_036a: Unknown result type (might be due to invalid IL or missing references)
		//IL_036f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0377: Unknown result type (might be due to invalid IL or missing references)
		//IL_037d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0384: Unknown result type (might be due to invalid IL or missing references)
		//IL_0389: Unknown result type (might be due to invalid IL or missing references)
		//IL_038f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0396: Unknown result type (might be due to invalid IL or missing references)
		//IL_039b: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_03db: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0407: Unknown result type (might be due to invalid IL or missing references)
		//IL_040c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0434: Unknown result type (might be due to invalid IL or missing references)
		//IL_0439: Unknown result type (might be due to invalid IL or missing references)
		//IL_0454: Unknown result type (might be due to invalid IL or missing references)
		//IL_0459: Unknown result type (might be due to invalid IL or missing references)
		//IL_0474: Unknown result type (might be due to invalid IL or missing references)
		//IL_0479: Unknown result type (might be due to invalid IL or missing references)
		//IL_0494: Unknown result type (might be due to invalid IL or missing references)
		//IL_0499: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_04db: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0508: Unknown result type (might be due to invalid IL or missing references)
		//IL_0543: Unknown result type (might be due to invalid IL or missing references)
		//IL_0548: Unknown result type (might be due to invalid IL or missing references)
		//IL_054f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0554: Unknown result type (might be due to invalid IL or missing references)
		//IL_055b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0560: Unknown result type (might be due to invalid IL or missing references)
		//IL_0567: Unknown result type (might be due to invalid IL or missing references)
		//IL_056c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0572: Unknown result type (might be due to invalid IL or missing references)
		//IL_0573: Unknown result type (might be due to invalid IL or missing references)
		//IL_0581: Unknown result type (might be due to invalid IL or missing references)
		//IL_0586: Unknown result type (might be due to invalid IL or missing references)
		//IL_05bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0612: Unknown result type (might be due to invalid IL or missing references)
		//IL_0618: Unknown result type (might be due to invalid IL or missing references)
		//IL_061f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0624: Unknown result type (might be due to invalid IL or missing references)
		//IL_0629: Unknown result type (might be due to invalid IL or missing references)
		//IL_063d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0643: Unknown result type (might be due to invalid IL or missing references)
		//IL_064a: Unknown result type (might be due to invalid IL or missing references)
		//IL_064f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0654: Unknown result type (might be due to invalid IL or missing references)
		Pack.Obj obj = pack.Get("HUD_Glass_1");
		if (obj == null || (Object)mats.Hud == (Object)null)
		{
			R("!! no HUD (glass or additive material missing)");
			return;
		}
		Vector3[] array = obj.v.Select((Vector3 p) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return p + OFF;
		}).ToArray();
		Vector3 c = Vector3.zero;
		Vector3[] array2 = array;
		foreach (Vector3 val in array2)
		{
			c += val;
		}
		c /= (float)array.Length;
		Vector3 val2 = Vector3.zero;
		array2 = obj.n;
		foreach (Vector3 val3 in array2)
		{
			val2 += val3;
		}
		val2.Normalize();
		if (Vector3.Dot(val2, eye - c) < 0f)
		{
			val2 = -val2;
		}
		Vector3 val4 = Vector3.ProjectOnPlane(Vector3.right, val2);
		Vector3 r = val4.normalized;
		val4 = Vector3.Cross(val2, r);
		Vector3 u = val4.normalized;
		if (u.y < 0f)
		{
			u = -u;
		}
		Vector2[] source = ((IEnumerable<Vector3>)array).Select((Func<Vector3, Vector2>)((Vector3 p) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0017: Unknown result type (might be due to invalid IL or missing references)
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Unknown result type (might be due to invalid IL or missing references)
			return new Vector2(Vector3.Dot(p - c, r), Vector3.Dot(p - c, u));
		})).ToArray();
		float num2 = source.Min((Vector2 q) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return q.x;
		});
		float num3 = source.Max((Vector2 q) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return q.x;
		});
		float num4 = source.Min((Vector2 q) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return q.y;
		});
		float num5 = source.Max((Vector2 q) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return q.y;
		});
		Vector2 ctr = new Vector2(source.Average((Vector2 q) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return q.x;
		}), source.Average((Vector2 q) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return q.y;
		}));
		Vector2[] hudPoly = source.OrderBy((Vector2 q) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			return Mathf.Atan2(q.y - ctr.y, q.x - ctr.x);
		}).ToArray();
		Vector3 val5 = val2 * 0.0015f;
		Mesh val6 = new Mesh
		{
			name = "mig31_hud"
		};
		val6.vertices = new Vector3[4]
		{
			c + r * num2 + u * num4 + val5,
			c + r * num3 + u * num4 + val5,
			c + r * num3 + u * num5 + val5,
			c + r * num2 + u * num5 + val5
		};
		val6.uv = new Vector2[4]
		{
			new Vector2(0f, 0f),
			new Vector2(1f, 0f),
			new Vector2(1f, 1f),
			new Vector2(0f, 1f)
		};
		val6.colors32 = new Color32[4]
		{
			new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue),
			new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue),
			new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue),
			new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue)
		};
		val6.triangles = new int[6] { 0, 1, 2, 0, 2, 3 };
		val6.RecalculateNormals();
		val6.RecalculateBounds();
		GameObject val7 = new GameObject("MiG31_HUD")
		{
			layer = 14
		};
		val7.transform.SetParent(cockpitPart, true);
		val7.transform.position = Vector3.zero;
		val7.transform.rotation = Quaternion.identity;
		val7.AddComponent<MeshFilter>().sharedMesh = val6;
		MeshRenderer val8 = val7.AddComponent<MeshRenderer>();
		((Renderer)val8).sharedMaterial = mats.Hud;
		((Renderer)val8).shadowCastingMode = (ShadowCastingMode)0;
		((Renderer)val8).receiveShadows = false;
		ck.hud = val8;
		ck.hudEye = eye;
		ck.hudC = c;
		ck.hudR = r;
		ck.hudU = u;
		ck.hudN = val2;
		ck.hudRect = new Vector4(num2, num3, num4, num5);
		ck.hudPoly = hudPoly;
		R($"HUD: {num3 - num2:F3} x {num5 - num4:F3} m, view az {Ang(c + r * num2).x:F1}..{Ang(c + r * num3).x:F1} el {Ang(c + u * num4).y:F1}..{Ang(c + u * num5).y:F1} deg");
		Vector2 Ang(Vector3 p)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_002d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0033: Unknown result type (might be due to invalid IL or missing references)
			//IL_0039: Unknown result type (might be due to invalid IL or missing references)
			//IL_0051: Unknown result type (might be due to invalid IL or missing references)
			Vector3 val9 = p - eye;
			float num6 = Mathf.Atan2(val9.x, val9.z) * 57.29578f;
			float y = val9.y;
			Vector2 val10 = new Vector2(val9.x, val9.z);
			return new Vector2(num6, Mathf.Atan2(y, val10.magnitude) * 57.29578f);
		}
	}

	private static void BuildGauges(MiG31Cockpit ck, Transform cockpitPart, Materials mats)
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0321: Unknown result type (might be due to invalid IL or missing references)
		//IL_029e: Unknown result type (might be due to invalid IL or missing references)
		List<Transform> list = new List<Transform>();
		List<string> list2 = new List<string>();
		List<int> list3 = new List<int>();
		foreach (Pack.Gauge gauge in pack.gauges)
		{
			Vector3 val = gauge.o + OFF;
			Transform transform = new GameObject("MiG31_gauge_" + gauge.kind).transform;
			transform.SetParent(cockpitPart, false);
			transform.position = val + gauge.z.normalized * 0.0012f;
			transform.rotation = Quaternion.LookRotation(gauge.z, gauge.y);
			if (gauge.kind == "hsi")
			{
				if (pack.rects.TryGetValue("g_hsi_card", out var value))
				{
					Mesh m = Disc("mig31_hsi_card", gauge.r * 0.96f, value);
					GameObject val2 = MeshGo("MiG31_hsi_card", transform, m, mats.Cockpit);
					list.Add(val2.transform);
					list2.Add("hsi");
					list3.Add(0);
				}
				Mesh m2 = Needle(gauge.r * 0.62f, gauge.r * 0.1f, gauge.r * 0.04f, 0f);
				MeshGo("MiG31_hsi_lubber", transform, m2, mats.Yellow).transform.localPosition = new Vector3(0f, 0f, 0.0012f);
				continue;
			}
			int num = ((!(gauge.kind == "alt") && !(gauge.kind == "clock") && !(gauge.kind == "rpm")) ? 1 : 2);
			for (int i = 0; i < num; i++)
			{
				float len;
				if (i != 0)
				{
					len = ((gauge.kind == "rpm") ? (gauge.r * 0.66f) : (gauge.r * 0.52f));
				}
				else
				{
					len = gauge.r * 0.82f;
				}
				Mesh m3 = Needle(len, gauge.r * ((i == 0) ? 0.075f : 0.11f), gauge.r * 0.025f, gauge.r * 0.22f);
				GameObject val3 = MeshGo("MiG31_needle_" + gauge.kind + i, transform, m3, mats.Needle);
				val3.transform.localPosition = new Vector3(0f, 0f, 0.0006f * (float)(i + 1));
				list.Add(val3.transform);
				list2.Add(gauge.kind);
				list3.Add(i);
			}
			Mesh m4 = Disc("mig31_hub", gauge.r * 0.09f, Vector4.zero);
			MeshGo("MiG31_hub", transform, m4, mats.Hub).transform.localPosition = new Vector3(0f, 0f, 0.0016f);
		}
		ck.needles = list.ToArray();
		ck.needleKinds = list2.ToArray();
		ck.needleHands = list3.ToArray();
		R(string.Format("gauges: {0} moving parts ({1})", list.Count, string.Join(",", list2.Distinct())));
	}

	private static GameObject MeshGo(string name, Transform parent, Mesh m, Material mat)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Expected Obj, but got Unknown
		GameObject val = new GameObject(name)
		{
			layer = 14
		};
		val.transform.SetParent(parent, false);
		val.AddComponent<MeshFilter>().sharedMesh = m;
		MeshRenderer val2 = val.AddComponent<MeshRenderer>();
		((Renderer)val2).sharedMaterial = mat;
		((Renderer)val2).shadowCastingMode = (ShadowCastingMode)0;
		return val;
	}

	private static Mesh Needle(float len, float w0, float w1, float tail)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Expected Obj, but got Unknown
		Vector3[] array = new Vector3[5]
		{
			new Vector3((0f - w0) / 2f, 0f - tail, 0f),
			new Vector3(w0 / 2f, 0f - tail, 0f),
			new Vector3(w1 / 2f, len, 0f),
			new Vector3((0f - w1) / 2f, len, 0f),
			new Vector3(0f, len + w1, 0f)
		};
		Mesh val = new Mesh
		{
			name = "mig31_needle"
		};
		val.vertices = array;
		val.triangles = FrontTris(array, new int[9] { 0, 1, 2, 0, 2, 3, 3, 2, 4 });
		val.uv = array.Select((Vector3 p) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			return Vector2.zero;
		}).ToArray();
		val.RecalculateNormals();
		val.RecalculateBounds();
		return val;
	}

	private static Mesh Disc(string name, float r, Vector4 rc, int seg = 40)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Expected Obj, but got Unknown
		List<Vector3> list = new List<Vector3> { Vector3.zero };
		List<Vector2> list2 = new List<Vector2>();
		float num = (rc.x + rc.z) / 2f;
		float num2 = (rc.y + rc.w) / 2f;
		float num3 = (rc.z - rc.x) / 2f * 0.985f;
		float num4 = (rc.w - rc.y) / 2f * 0.985f;
		list2.Add(new Vector2(num, num2));
		for (int i = 0; i < seg; i++)
		{
			float num5 = (float)Math.PI * 2f * (float)i / (float)seg;
			Vector3 val = new Vector3(Mathf.Cos(num5) * r, Mathf.Sin(num5) * r, 0f);
			list.Add(val);
			list2.Add(new Vector2(num - val.x / r * num3, num2 + val.y / r * num4));
		}
		List<int> list3 = new List<int>();
		for (int j = 0; j < seg; j++)
		{
			list3.Add(0);
			list3.Add(1 + j);
			list3.Add(1 + (j + 1) % seg);
		}
		Mesh val2 = new Mesh
		{
			name = name
		};
		val2.SetVertices(list);
		val2.SetUVs(0, list2);
		val2.triangles = FrontTris(list.ToArray(), list3.ToArray());
		val2.RecalculateNormals();
		val2.RecalculateBounds();
		return val2;
	}

	private static int[] FrontTris(Vector3[] v, int[] t)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		int[] array = (int[])t.Clone();
		for (int i = 0; i + 2 < array.Length; i += 3)
		{
			if (Vector3.Dot(Vector3.Cross(v[array[i + 1]] - v[array[i]], v[array[i + 2]] - v[array[i]]), Vector3.forward) < 0f)
			{
				int num = array[i + 1];
				array[i + 1] = array[i + 2];
				array[i + 2] = num;
			}
		}
		return array;
	}

	private static void SetupEffects(GameObject tpl)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_07bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_07c6: Expected Obj, but got Unknown
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Expected Obj, but got Unknown
		//IL_07ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0988: Unknown result type (might be due to invalid IL or missing references)
		//IL_098d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0991: Unknown result type (might be due to invalid IL or missing references)
		//IL_099c: Expected Obj, but got Unknown
		//IL_0252: Unknown result type (might be due to invalid IL or missing references)
		//IL_0259: Expected Obj, but got Unknown
		//IL_0273: Unknown result type (might be due to invalid IL or missing references)
		//IL_0287: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02be: Expected Obj, but got Unknown
		//IL_09ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_09f9: Expected Obj, but got Unknown
		//IL_09a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_09be: Unknown result type (might be due to invalid IL or missing references)
		//IL_09c9: Expected Obj, but got Unknown
		//IL_02d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_09cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0858: Unknown result type (might be due to invalid IL or missing references)
		//IL_0863: Expected Obj, but got Unknown
		//IL_02d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e8: Expected Obj, but got Unknown
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_089c: Unknown result type (might be due to invalid IL or missing references)
		//IL_08b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_08ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_08ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_0867: Unknown result type (might be due to invalid IL or missing references)
		//IL_0872: Expected Obj, but got Unknown
		//IL_02f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a17: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a2f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Expected Obj, but got Unknown
		//IL_02fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0301: Unknown result type (might be due to invalid IL or missing references)
		//IL_030c: Expected Obj, but got Unknown
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0319: Unknown result type (might be due to invalid IL or missing references)
		//IL_030e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b74: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b7f: Expected Obj, but got Unknown
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Expected Obj, but got Unknown
		//IL_031e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0322: Unknown result type (might be due to invalid IL or missing references)
		//IL_032d: Expected Obj, but got Unknown
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_0521: Unknown result type (might be due to invalid IL or missing references)
		//IL_0528: Expected Obj, but got Unknown
		//IL_0542: Unknown result type (might be due to invalid IL or missing references)
		//IL_0556: Unknown result type (might be due to invalid IL or missing references)
		//IL_0576: Unknown result type (might be due to invalid IL or missing references)
		//IL_0582: Unknown result type (might be due to invalid IL or missing references)
		//IL_058d: Expected Obj, but got Unknown
		//IL_0361: Unknown result type (might be due to invalid IL or missing references)
		//IL_0366: Unknown result type (might be due to invalid IL or missing references)
		//IL_036b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0375: Unknown result type (might be due to invalid IL or missing references)
		//IL_037a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0381: Unknown result type (might be due to invalid IL or missing references)
		//IL_0386: Unknown result type (might be due to invalid IL or missing references)
		//IL_038d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0392: Unknown result type (might be due to invalid IL or missing references)
		//IL_0399: Unknown result type (might be due to invalid IL or missing references)
		//IL_039e: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Expected Obj, but got Unknown
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03db: Unknown result type (might be due to invalid IL or missing references)
		//IL_03dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_03df: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0409: Unknown result type (might be due to invalid IL or missing references)
		//IL_040b: Unknown result type (might be due to invalid IL or missing references)
		//IL_040d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0412: Unknown result type (might be due to invalid IL or missing references)
		//IL_0414: Unknown result type (might be due to invalid IL or missing references)
		//IL_0419: Unknown result type (might be due to invalid IL or missing references)
		//IL_041b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0420: Unknown result type (might be due to invalid IL or missing references)
		//IL_0422: Unknown result type (might be due to invalid IL or missing references)
		//IL_0426: Unknown result type (might be due to invalid IL or missing references)
		//IL_0431: Expected Obj, but got Unknown
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_05db: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_05fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0443: Unknown result type (might be due to invalid IL or missing references)
		//IL_0609: Unknown result type (might be due to invalid IL or missing references)
		//IL_060e: Unknown result type (might be due to invalid IL or missing references)
		//IL_061b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0626: Expected Obj, but got Unknown
		//IL_044e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0453: Unknown result type (might be due to invalid IL or missing references)
		//IL_048e: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_04aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_04af: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04db: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0508: Unknown result type (might be due to invalid IL or missing references)
		//IL_0449: Unknown result type (might be due to invalid IL or missing references)
		//IL_0653: Unknown result type (might be due to invalid IL or missing references)
		//IL_062f: Unknown result type (might be due to invalid IL or missing references)
		//IL_063a: Expected Obj, but got Unknown
		//IL_0675: Unknown result type (might be due to invalid IL or missing references)
		//IL_0643: Unknown result type (might be due to invalid IL or missing references)
		//IL_0648: Unknown result type (might be due to invalid IL or missing references)
		//IL_0684: Unknown result type (might be due to invalid IL or missing references)
		//IL_06a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_06c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_06db: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0710: Unknown result type (might be due to invalid IL or missing references)
		//IL_072e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0742: Unknown result type (might be due to invalid IL or missing references)
		//IL_0756: Unknown result type (might be due to invalid IL or missing references)
		//IL_076a: Unknown result type (might be due to invalid IL or missing references)
		int num = 0;
		List<Renderer> list = new List<Renderer>();
		List<Renderer> list2 = new List<Renderer>();
		JetNozzle[] componentsInChildren = tpl.GetComponentsInChildren<JetNozzle>(true);
		Vector3 val = E("Thrust_R");
		Vector3 val2 = E("Thrust_L");
		JetNozzle[] array = componentsInChildren;
		foreach (JetNozzle val3 in array)
		{
			Set(val3, "IRMin", 1.8f);
			Set(val3, "IRMax", 7.5f);
			Transform value = Traverse.Create((object)val3).Field("thrustTransform").GetValue<Transform>();
			float num2 = 0f;
			num2 = ((!((Object)value != (Object)null)) ? tpl.transform.InverseTransformPoint(((Component)val3).transform.position).x : tpl.transform.InverseTransformPoint(value.position).x);
			string text = ((num2 >= 0f) ? "R" : "L");
			Vector3 val4 = ((text == "L") ? val2 : val);
			Vector3 val5 = (((Object)value != (Object)null) ? value.position : ((Component)val3).transform.position);
			if ((Object)value != (Object)null)
			{
				value.position = val4;
				value.rotation = tpl.transform.rotation;
			}
			object value2 = Traverse.Create((object)val3).Field("heatHaze").GetValue();
			if (value2 != null)
			{
				ParticleSystem value3 = Traverse.Create(value2).Field("system").GetValue<ParticleSystem>();
				if ((Object)value3 != (Object)null)
				{
					((Component)value3).transform.position = val4;
					((Component)value3).gameObject.SetActive(true);
					if (!value3.isPlaying)
					{
						value3.Play();
					}
					R("heat haze " + text + " -> " + V(val4));
				}
			}
			if (!(Traverse.Create((object)val3).Field("afterburners").GetValue() is Array array2))
			{
				continue;
			}
			foreach (object item in array2)
			{
				Traverse val6 = Traverse.Create(item);
				Renderer value4 = val6.Field("flameRenderer").GetValue<Renderer>();
				Renderer value5 = val6.Field("nozzleGlowRenderer").GetValue<Renderer>();
				Transform value6 = val6.Field("thrustDirection").GetValue<Transform>();
				GameObject val7 = new GameObject($"MiG31_FlameScaler_{text}_{num}");
				val7.transform.SetParent(tpl.transform, false);
				val7.transform.position = val4;
				val7.transform.rotation = tpl.transform.rotation;
				val7.transform.localScale = new Vector3(0.85f, 0.85f, 1.3f);
				Quaternion val8 = (((Object)value4 != (Object)null) ? ((Component)value4).transform.rotation : tpl.transform.rotation);
				Vector3 localScale = (((Object)value4 != (Object)null) ? ((Component)value4).transform.lossyScale : Vector3.one);
				Vector3 val9 = (((Object)value4 != (Object)null) ? ((Component)value4).transform.position : val5);
				if ((Object)value4 != (Object)null)
				{
					((Component)value4).gameObject.SetActive(true);
					value4.enabled = true;
					((Component)value4).transform.SetParent(val7.transform, false);
					Vector3 val10 = -tpl.transform.forward;
					Vector3[] array3 = new Vector3[6]
					{
						Vector3.right,
						Vector3.up,
						Vector3.forward,
						Vector3.left,
						Vector3.down,
						Vector3.back
					};
					Vector3 val11 = Vector3.forward;
					float num3 = -2f;
					Vector3[] array4 = array3;
					foreach (Vector3 val12 in array4)
					{
						float num4 = Vector3.Dot(val8 * val12, val10);
						if (num4 > num3)
						{
							num3 = num4;
							val11 = val12;
						}
					}
					Quaternion val13 = Quaternion.FromToRotation(val8 * val11, val10) * val8;
					float num5 = Vector3.Dot(val9 - (((Object)value != (Object)null && ((Component)value4).transform.IsChildOf(value)) ? value.position : val5), val10);
					num5 = Mathf.Clamp(num5, -0.5f, 3f);
					((Component)value4).transform.localPosition = new Vector3(0f, 0f, (0f - num5) / 1.3f);
					((Component)value4).transform.localRotation = Quaternion.Inverse(tpl.transform.rotation) * val13;
					R($"flame {text}: axis {val11} was {Vector3.Angle(val8 * val11, val10):F1} deg off, along {num5:F2}");
					((Component)value4).transform.localScale = localScale;
				}
				GameObject val14 = new GameObject($"MiG31_GlowScaler_{text}_{num}");
				val14.transform.SetParent(tpl.transform, false);
				val14.transform.position = val4;
				val14.transform.rotation = tpl.transform.rotation;
				val14.transform.localScale = new Vector3(1f, 1.58f, 1f);
				if ((Object)value5 != (Object)null)
				{
					((Component)value5).gameObject.SetActive(true);
					value5.enabled = true;
					((Component)value5).transform.SetParent(val14.transform, false);
					((text == "L") ? list : list2).Add(value5);
					((Component)value5).transform.localPosition = Vector3.zero;
					((Component)value5).transform.localRotation = Quaternion.identity;
					((Component)value5).transform.localScale = Vector3.one;
					try
					{
						Bounds val15 = value5.localBounds;
						MeshFilter component = ((Component)value5).GetComponent<MeshFilter>();
						if ((Object)component != (Object)null && (Object)component.sharedMesh != (Object)null)
						{
							val15 = component.sharedMesh.bounds;
						}
						float nozzleGlowRadius = MiG31Plugin.NozzleGlowRadius;
						float num6 = ((val15.size.x > 0.01f) ? (2f * nozzleGlowRadius / val15.size.x) : 1f);
						float num7 = ((val15.size.y > 0.01f) ? (2f * nozzleGlowRadius / val15.size.y) : 1f);
						val14.transform.localScale = new Vector3(num6, num7, 1f);
						((Component)value5).transform.localPosition = new Vector3(0f - val15.center.x, 0f - val15.center.y, 0f - val15.center.z + MiG31Plugin.NozzleGlowDepth);
						R($"glow {text}: mesh {val15.size.x:F3} x {val15.size.y:F3} x {val15.size.z:F3} centre {val15.center} -> scale {num6:F2} x {num7:F2} (radius {nozzleGlowRadius:F2} m)");
					}
					catch (Exception ex)
					{
						R("!! glow size: " + ex.Message);
					}
				}
				if ((Object)value6 != (Object)null)
				{
					value6.position = val4;
				}
				num++;
			}
		}
		R($"afterburner: circularized {num} authentic nozzle flame/glow & heat haze to MiG-31 exits");
		try
		{
			for (int k = 0; k < list.Count; k++)
			{
				if (list2.Count <= 0)
				{
					break;
				}
				Renderer val16 = list2[Mathf.Min(k, list2.Count - 1)];
				Renderer val17 = list[k];
				MeshFilter component2 = ((Component)val16).GetComponent<MeshFilter>();
				MeshFilter component3 = ((Component)val17).GetComponent<MeshFilter>();
				if ((Object)component2 != (Object)null && (Object)component3 != (Object)null)
				{
					component3.sharedMesh = component2.sharedMesh;
				}
				val17.sharedMaterials = val16.sharedMaterials;
				((Component)val17).transform.localPosition = ((Component)val16).transform.localPosition;
				((Component)val17).transform.localRotation = ((Component)val16).transform.localRotation;
				((Component)val17).transform.localScale = ((Component)val16).transform.localScale;
				((Component)val17).transform.parent.localScale = ((Component)val16).transform.parent.localScale;
				R($"glow L{k}: copied from R (mesh, material, size)");
			}
		}
		catch (Exception ex2)
		{
			R("!! glow mirror: " + ex2.Message);
		}
		string[] array5 = new string[2] { "L", "R" };
		foreach (string text2 in array5)
		{
			Transform val18 = Find("thrustTransform_" + text2);
			Vector3 position = E("Thrust_" + text2);
			if ((Object)val18 != (Object)null)
			{
				val18.position = position;
				Transform val19 = FindUnder(val18, "heat_haze_" + text2);
				if ((Object)val19 != (Object)null)
				{
					val19.position = position;
				}
			}
			Transform val20 = Find("navlight_" + text2 + "_effects");
			if ((Object)val20 != (Object)null)
			{
				val20.position = E((text2 == "L") ? "NavLight_L_Red" : "NavLight_R_Green");
				R("navlight " + text2 + " -> " + V(val20.position));
			}
			Move("wingtipvortex_" + text2, "WingtipVortex_" + text2);
			Move("wingVapor_" + text2, "WingVapor_" + text2);
			Move("flareEjector_" + text2, "Countermeasures_" + text2);
		}
		float num8 = 16350f;
		FuelTank[] componentsInChildren2 = tpl.GetComponentsInChildren<FuelTank>(true);
		float num9 = 0f;
		FuelTank[] array6 = componentsInChildren2;
		foreach (FuelTank o in array6)
		{
			num9 += Get<float>(o, "fuelCapacity");
		}
		float num10 = ((num9 > 0f) ? (num8 / num9) : 1.4756f);
		float num11 = 0f;
		array6 = componentsInChildren2;
		foreach (FuelTank o2 in array6)
		{
			Mul(o2, "fuelCapacity", num10);
			num11 += Get<float>(o2, "fuelCapacity");
		}
		R($"fuel: calibrated to real-world MiG-31 capacity: {num11:F0} kg (x{num10:F3})");
		Radar componentInChildren = tpl.GetComponentInChildren<Radar>(true);
		if ((Object)componentInChildren != (Object)null)
		{
			componentInChildren.RadarParameters.maxRange *= 1.9f;
			componentInChildren.RadarParameters.maxSignal *= 1.5f;
			Traverse.Create((object)componentInChildren).Field("jamTolerance").SetValue((object)0.9f);
			Traverse.Create((object)componentInChildren).Field("radarCone").SetValue((object)75f);
		}
	}

	private static void Move(string kr, string emp)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Expected Obj, but got Unknown
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		Transform val = Find(kr);
		if ((Object)val == (Object)null || !HasE(emp))
		{
			R("!! move " + kr + " -> " + emp + " failed");
		}
		else
		{
			val.position = E(emp);
		}
	}

	private static void SetupWeapons(GameObject tpl)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected Obj, but got Unknown
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Expected Obj, but got Unknown
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_0248: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		WeaponManager weaponManager = tpl.GetComponent<Aircraft>().weaponManager;
		if ((Object)weaponManager == (Object)null || weaponManager.hardpointSets == null)
		{
			R("!! no weapon manager");
			return;
		}
		RemoveSets(weaponManager, "Dorsal Mount", "Rear Weapon Bay", "Tail Hook");
		HardpointSet[] hardpointSets = weaponManager.hardpointSets;
		foreach (HardpointSet val in hardpointSets)
		{
			for (int j = 0; j < val.hardpoints.Count; j++)
			{
				Hardpoint val2 = val.hardpoints[j];
				if ((Object)(val2?.transform) == (Object)null)
				{
					continue;
				}
				string text = ((val2.transform.position.x < 0f) ? "L" : "R");
				Vector3? val3 = null;
				bool flag = false;
				switch (val.name)
				{
				case "Internal Cannon":
					val3 = E("Gun_Muzzle") + new Vector3(0f, 0f, 0.05f);
					break;
				case "Forward Weapon Bay":
					val3 = Pylon("C1");
					flag = true;
					break;
				case "Side Weapon Bays":
					val3 = Pylon(text + "1");
					flag = true;
					break;
				case "Outer Wing Pylons":
					val3 = Pylon(text + "4");
					break;
				default:
					if (((Object)val2.transform).name.StartsWith("hardpoint_pylon_") && ((Object)val2.transform).name.EndsWith("1"))
					{
						val3 = Pylon(text + "3");
					}
					else if (((Object)val2.transform).name.StartsWith("hardpoint_pylon_") && ((Object)val2.transform).name.EndsWith("2"))
					{
						val3 = Pylon(text + "4");
					}
					break;
				case "Tail Hook":
					break;
				}
				if (val3.HasValue)
				{
					val2.transform.position = val3.Value;
					if (flag)
					{
						val2.bayDoors = new BayDoor[0];
						val2.doorOpenDuration = 0f;
					}
					R($"hardpoint {val.name}[{j}] {((Object)val2.transform).name} -> {V(val3.Value)}");
				}
			}
		}
		AddRearBelly(tpl, weaponManager);
		ExclusiveBelly(weaponManager);
		RelocateGun(tpl);
		static Vector3 Pylon(string n)
		{
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			return E("MiG31_Pylon_" + n + "_Mount");
		}
	}

	private static void ExclusiveBelly(WeaponManager wm)
	{
		HardpointSet[] hardpointSets = wm.hardpointSets;
		int num = Array.FindIndex(hardpointSets, (HardpointSet x) => x != null && x.name == "Forward Weapon Bay");
		int[] array = new int[2]
		{
			Array.FindIndex(hardpointSets, (HardpointSet x) => x != null && x.name == "Side Weapon Bays"),
			Array.FindIndex(hardpointSets, (HardpointSet x) => x != null && x.name == "Rear Belly Stations")
		};
		if (num < 0)
		{
			R("!! centre station not found, no exclusivity");
			return;
		}
		int[] array2 = array;
		foreach (int num3 in array2)
		{
			if (num3 >= 0)
			{
				if (hardpointSets[num].precludingHardpointSets == null)
				{
					hardpointSets[num].precludingHardpointSets = new List<byte>();
				}
				if (hardpointSets[num3].precludingHardpointSets == null)
				{
					hardpointSets[num3].precludingHardpointSets = new List<byte>();
				}
				if (!hardpointSets[num].precludingHardpointSets.Contains((byte)num3))
				{
					hardpointSets[num].precludingHardpointSets.Add((byte)num3);
				}
				if (!hardpointSets[num3].precludingHardpointSets.Contains((byte)num))
				{
					hardpointSets[num3].precludingHardpointSets.Add((byte)num);
				}
			}
		}
		R(string.Format("centre heavy station [{0}] <-> belly stations [{1}] mutually exclusive", num, string.Join(",", array)));
	}

	private static void RemoveSets(WeaponManager wm, params string[] names)
	{
		HardpointSet[] hardpointSets = wm.hardpointSets;
		List<int> list = new List<int>();
		List<HardpointSet> list2 = new List<HardpointSet>();
		for (int i = 0; i < hardpointSets.Length; i++)
		{
			if (hardpointSets[i] == null || names.Contains(hardpointSets[i].name))
			{
				list.Add(-1);
				continue;
			}
			list.Add(list2.Count);
			list2.Add(hardpointSets[i]);
		}
		foreach (HardpointSet item in list2)
		{
			if (item.precludingHardpointSets == null)
			{
				continue;
			}
			List<byte> list3 = new List<byte>();
			foreach (byte precludingHardpointSet in item.precludingHardpointSets)
			{
				if (precludingHardpointSet < list.Count && list[precludingHardpointSet] >= 0)
				{
					list3.Add((byte)list[precludingHardpointSet]);
				}
			}
			item.precludingHardpointSets = list3;
		}
		wm.hardpointSets = list2.ToArray();
		R(string.Format("hardpoint sets: {0} -> {1} (removed {2})", hardpointSets.Length, list2.Count, string.Join(", ", names)));
	}

	private static void RelocateGun(GameObject tpl)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Expected Obj, but got Unknown
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Expected Obj, but got Unknown
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Expected Obj, but got Unknown
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		Vector3 val = new Vector3(1.15f, 0.68f, 4.35f) + OFF;
		Vector3 val2 = (HasE("Gun_Muzzle") ? E("Gun_Muzzle") : val);
		int num = 0;
		int num2 = 0;
		Gun[] componentsInChildren = tpl.GetComponentsInChildren<Gun>(true);
		foreach (Gun o in componentsInChildren)
		{
			num2++;
			Transform[] array = Get<Transform[]>(o, "muzzles");
			if (array != null)
			{
				Transform[] array2 = array;
				foreach (Transform val3 in array2)
				{
					if ((Object)val3 != (Object)null)
					{
						val3.position = val2;
						val3.rotation = tpl.transform.rotation;
						num++;
					}
				}
			}
			ParticleSystem[] array3 = Get<ParticleSystem[]>(o, "muzzleParticles");
			if (array3 != null)
			{
				ParticleSystem[] array4 = array3;
				foreach (ParticleSystem val4 in array4)
				{
					if ((Object)val4 != (Object)null)
					{
						((Component)val4).transform.position = val2;
						((Component)val4).transform.rotation = tpl.transform.rotation;
					}
				}
			}
			Transform val5 = Get<Transform>(o, "ejectionTransform");
			if ((Object)val5 != (Object)null)
			{
				val5.position = val2 + new Vector3(0.08f, -0.15f, -0.5f);
			}
		}
		R($"gun: {num2} gun(s), {num} muzzle(s) -> MiG-31 gun port {V(val2)}");
	}

	private static void AddRearBelly(GameObject tpl, WeaponManager wm)
	{
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Expected Obj, but got Unknown
		HardpointSet val = wm.hardpointSets.FirstOrDefault((HardpointSet s) => s != null && s.name == "Side Weapon Bays");
		if (val == null || val.hardpoints == null || val.hardpoints.Count < 2)
		{
			R("!! outer pylon source set not found");
			return;
		}
		FieldInfo pylonField = AccessTools.Field(typeof(Hardpoint), "pylonOptions");
		Array emptyPylons = Array.CreateInstance(pylonField.FieldType.GetElementType(), 0);
		Hardpoint val2 = val.hardpoints.First((Hardpoint h) =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Expected Obj, but got Unknown
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			return (Object)h.transform != (Object)null && h.transform.position.x < 0f;
		});
		Hardpoint val3 = val.hardpoints.First((Hardpoint h) =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Expected Obj, but got Unknown
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			return (Object)h.transform != (Object)null && h.transform.position.x > 0f;
		});
		HardpointSet val4 = new HardpointSet
		{
			name = "Rear Belly Stations",
			weaponOptions = val.weaponOptions,
			precludingHardpointSets = new List<byte>(),
			hardpoints = new List<Hardpoint>
			{
				MakeHp(val2, "L2"),
				MakeHp(val3, "R2")
			}
		};
		wm.hardpointSets = CollectionExtensions.AddToArray<HardpointSet>(wm.hardpointSets, val4);
		R($"added rear belly station (2 hardpoints) with {val4.weaponOptions?.Count ?? 0} weapon options");
		Hardpoint MakeHp(Hardpoint val6, string pylon)
		{
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			//IL_0027: Expected Obj, but got Unknown
			//IL_0033: Unknown result type (might be due to invalid IL or missing references)
			//IL_003e: Expected Obj, but got Unknown
			//IL_0064: Unknown result type (might be due to invalid IL or missing references)
			//IL_0076: Unknown result type (might be due to invalid IL or missing references)
			//IL_0081: Expected Obj, but got Unknown
			//IL_009b: Unknown result type (might be due to invalid IL or missing references)
			//IL_008e: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
			//IL_0107: Expected Obj, but got Unknown
			Vector3 position = E("MiG31_Pylon_" + pylon + "_Mount");
			GameObject val5 = new GameObject("MiG31_hardpoint_" + pylon);
			val5.transform.SetParent(((Object)val6.part != (Object)null) ? ((Component)val6.part).transform : tpl.transform, false);
			val5.transform.position = position;
			val5.transform.rotation = (((Object)val6.transform != (Object)null) ? val6.transform.rotation : tpl.transform.rotation);
			Hardpoint val7 = new Hardpoint
			{
				transform = val5.transform,
				part = val6.part,
				bayDoors = new BayDoor[0],
				doorOpenDuration = 0f,
				Pylon = null,
				Plug = null,
				BuiltInWeapons = new Weapon[0],
				BuiltInTurrets = new Turret[0],
				HardpointIndex = -1
			};
			pylonField.SetValue(val7, emptyPylons);
			return val7;
		}
	}

	private static void SetupDebris(GameObject tpl, List<Made> made)
	{
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_0206: Unknown result type (might be due to invalid IL or missing references)
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0223: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		List<IGrouping<string, Made>> list = (from m in made
			where (m.o.flags & 0x10) != 0
			group m by m.o.surf).ToList();
		List<Transform> list2 = new List<Transform>();
		List<int> list3 = new List<int>();
		List<bool> list4 = new List<bool>();
		List<Vector3> list5 = new List<Vector3>();
		List<UnitPart> list6 = new List<UnitPart>();
		foreach (IGrouping<string, Made> item in list)
		{
			Transform attach = item.First().attach;
			UnitPart componentInParent = ((Component)attach).GetComponentInParent<UnitPart>(true);
			int num = list6.IndexOf(componentInParent);
			if (num < 0)
			{
				list6.Add(componentInParent);
				num = list6.Count - 1;
			}
			Bounds bounds = item.First().o.bounds;
			foreach (Made item2 in item)
			{
				bounds.Encapsulate(item2.o.bounds);
			}
			Transform transform = new GameObject("MiG31_chunk_" + item.Key.Replace(':', '_')).transform;
			transform.SetParent(attach, false);
			transform.position = bounds.center + OFF;
			transform.rotation = Quaternion.identity;
			foreach (Made item3 in item)
			{
				item3.go.transform.SetParent(transform, true);
			}
			list2.Add(transform);
			list3.Add(num);
			list5.Add(bounds.size);
			list4.Add(item: false);
		}
		for (int num2 = 0; num2 < list6.Count; num2++)
		{
			int num3 = -1;
			float num4 = float.MaxValue;
			for (int num5 = 0; num5 < list2.Count; num5++)
			{
				if (list3[num5] == num2)
				{
					Vector3 val = list2[num5].position - ((Component)list6[num2]).transform.position;
					float sqrMagnitude = val.sqrMagnitude;
					if (sqrMagnitude < num4)
					{
						num4 = sqrMagnitude;
						num3 = num5;
					}
				}
			}
			if (num3 >= 0)
			{
				list4[num3] = true;
			}
		}
		MiG31Debris miG31Debris = tpl.AddComponent<MiG31Debris>();
		miG31Debris.aircraft = tpl.GetComponent<Aircraft>();
		miG31Debris.parts = list6.ToArray();
		miG31Debris.chunks = list2.ToArray();
		miG31Debris.chunkPart = list3.ToArray();
		miG31Debris.core = list4.ToArray();
		miG31Debris.sizes = list5.ToArray();
		miG31Debris.enabledDebris = true;
		R($"debris: {list2.Count} chunks on {list6.Count} parts");
	}

	private static void SetupLod(GameObject tpl, List<Made> made)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Expected Obj, but got Unknown
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Expected Obj, but got Unknown
		LODGroup component = tpl.GetComponent<LODGroup>();
		if ((Object)component == (Object)null)
		{
			return;
		}
		LOD[] lODs = component.GetLODs();
		if (lODs.Length == 0)
		{
			return;
		}
		List<Renderer> list = (from r in tpl.GetComponentsInChildren<MeshRenderer>(true)
			where ((Object)r).name.StartsWith("MiG31_")
			select r).Select((Func<MeshRenderer, Renderer>)((MeshRenderer r) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Expected Obj, but got Unknown
			return (Renderer)r;
		})).ToList();
		List<Renderer> list2 = made.Where((Made m) => (m.o.flags & 1) != 0 || m.o.kind == 2).Select((Func<Made, Renderer>)((Made m) =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Renderer)m.mr;
		})).ToList();
		MeshRenderer[] componentsInChildren = tpl.GetComponentsInChildren<MeshRenderer>(true);
		foreach (MeshRenderer val in componentsInChildren)
		{
			if (((Object)val).name.StartsWith("MiG31_flame_"))
			{
				list2.Add((Renderer)val);
			}
		}
		lODs[0].renderers = lODs[0].renderers.Where((Renderer r) =>
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Object)r != (Object)null;
		}).Concat(list).Distinct()
			.ToArray();
		if (lODs.Length > 1)
		{
			lODs[1].renderers = lODs[1].renderers.Where((Renderer r) =>
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				//IL_000c: Expected Obj, but got Unknown
				return (Object)r != (Object)null;
			}).Concat(list2).Distinct()
				.ToArray();
		}
		component.SetLODs(lODs);
		component.RecalculateBounds();
		R($"LOD0 +{list.Count}, LOD1 +{list2.Count}");
	}

	private static void SetupRuntime(GameObject tpl, List<Made> made)
	{
		MiG31Runtime miG31Runtime = tpl.AddComponent<MiG31Runtime>();
		miG31Runtime.aircraft = tpl.GetComponent<Aircraft>();
		List<Made> source = made.Where((Made m) => m.o.mats.Contains(0)).ToList();
		miG31Runtime.skin = ((IEnumerable<Made>)source).Select((Func<Made, Renderer>)((Made m) =>
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Expected Obj, but got Unknown
			return (Renderer)m.mr;
		})).ToArray();
		miG31Runtime.skinParts = source.Select((Made m) => ((Component)m.go.transform).GetComponentInParent<UnitPart>(true)).ToArray();
		miG31Runtime.gameShader = Materials.GameSkin;
	}

	private static void SetupFlightModel(GameObject tpl, LandingGear[] gears)
	{
		//IL_0309: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Expected Obj, but got Unknown
		//IL_053e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0544: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fd: Expected Obj, but got Unknown
		float num = Mathf.Clamp(1.4f, 0.5f, 3f);
		float num2 = Mathf.Clamp(0.76f, 0.3f, 1.5f);
		float num3 = Mathf.Clamp(1.2f, 0.5f, 2f);
		float num4 = Mathf.Lerp(1f, num3 * num3, 0.6f);
		float num5 = Mathf.Lerp(1f, num3 * num3, 0.12f);
		float num6 = 0f;
		float num7 = 0f;
		UnitPart[] componentsInChildren = tpl.GetComponentsInChildren<UnitPart>(true);
		foreach (UnitPart val in componentsInChildren)
		{
			num6 += val.mass;
			val.mass *= num;
			num7 += val.mass;
			string text = ((Object)val).name.ToLowerInvariant();
			if (text.Contains("cockpit") || text.Contains("cabin") || text.Contains("nose"))
			{
				Traverse val2 = Traverse.Create((object)val).Field("armorProperties");
				if (val2.FieldExists())
				{
					val2.Field("pierceArmor").SetValue((object)45f);
					val2.Field("pierceTolerance").SetValue((object)25f);
					val2.Field("blastArmor").SetValue((object)120f);
					val2.Field("blastTolerance").SetValue((object)12f);
				}
				val.hitPoints = 250f;
			}
			AeroPart val3 = (AeroPart)((val is AeroPart) ? val : null);
			if ((Object)(object)val3 == (Object)null)
			{
				continue;
			}
			Mul(val3, "wingArea", num4);
			val3.dragArea *= num5 * MiG31Plugin.DragScale;
			if (!(Traverse.Create((object)val3).Field("joints").GetValue() is Array array))
			{
				continue;
			}
			foreach (object item in array)
			{
				if (item != null)
				{
					Mul(item, "breakForce", num * num3 * 2.4f);
					Mul(item, "breakTorque", num * num3 * num3 * 2.4f);
				}
			}
		}
		ControlSurface[] componentsInChildren2 = tpl.GetComponentsInChildren<ControlSurface>(true);
		foreach (ControlSurface o in componentsInChildren2)
		{
			Mul(o, "pitchRange", Mathf.Lerp(1f, num2, 0.7f));
			Mul(o, "rollRange", num2);
			Mul(o, "yawRange", Mathf.Lerp(1f, num2, 0.5f));
		}
		float num8 = Mathf.Clamp(MiG31Plugin.ThrustScale, 0.5f, 2.5f);
		float num9 = 0f;
		float num10 = 0f;
		int num11 = 0;
		Turbojet[] componentsInChildren3 = tpl.GetComponentsInChildren<Turbojet>(true);
		foreach (Turbojet val4 in componentsInChildren3)
		{
			Set<Vector3>(val4, "thrustVectoring", Vector3.zero);
			num9 += val4.maxThrust;
			num10 += Get<float>(val4, "maxSpeed");
			num11++;
			val4.maxThrust *= num8;
			try
			{
				AnimationCurve value = Traverse.Create((object)val4).Field("altitudeThrust").GetValue<AnimationCurve>();
				if (value != null && MiG31Plugin.AltitudeThrust < 0.999f)
				{
					Keyframe[] keys = value.keys;
					for (int j = 0; j < keys.Length; j++)
					{
						if (keys[j].value > 0f && keys[j].value < 1f)
						{
							keys[j].value = Mathf.Pow(keys[j].value, MiG31Plugin.AltitudeThrust);
						}
					}
					Traverse.Create((object)val4).Field("altitudeThrust").SetValue((object)new AnimationCurve(keys));
				}
			}
			catch (Exception ex)
			{
				R("!! altitude thrust: " + ex.Message);
			}
			Set(val4, "maxSpeed", MiG31Plugin.EngineMaxSpeed);
		}
		if (num11 > 0)
		{
			R($"engines: {num11}x  base maxThrust/engine {num9 / (float)num11:F0} -> {num9 / (float)num11 * num8:F0} N, Vmax {MiG31Plugin.EngineMaxSpeed:F0} m/s");
		}
		ControlsFilter[] componentsInChildren4 = tpl.GetComponentsInChildren<ControlsFilter>(true);
		for (int k = 0; k < componentsInChildren4.Length; k++)
		{
			object value2 = Traverse.Create((object)componentsInChildren4[k]).Field("flyByWire").GetValue();
			if (value2 != null)
			{
				Set(value2, "gLimitPositive", 5.5f);
				Mul(value2, "maxRollSpeed", num2);
				Mul(value2, "maxRollAngularVel", num2);
				Mul(value2, "maxPitchAngularVel", Mathf.Lerp(1f, num2, 0.8f));
				Set(value2, "alphaLimiter", 18f);
				Mul(value2, "cornerSpeed", 1.15f);
				Set<Vector3>(value2, "inputSmoothing", new Vector3(0.06f, 0.05f, 0.05f) / num2);
			}
		}
		foreach (LandingGear o2 in gears)
		{
			Mul(o2, "foldSpeed", Mathf.Clamp(0.5f, 0.2f, 2f));
			Mul(o2, "springRate", num);
			Mul(o2, "dampingRate", num);
			Mul(o2, "mass", num);
		}
		R($"flight model: mass {num6:F0} -> {num7:F0} kg, wing area x{num4:F2}, drag x{num5:F2}, thrust x{num8}, agility {num2}, no TVC, g limit {5.5f}, gear speed x{0.5f}");
	}

	private static void SetupParameters(AircraftParameters par, AircraftParameters donor)
	{
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Expected Obj, but got Unknown
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Expected Obj, but got Unknown
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Expected Obj, but got Unknown
		par.aircraftGLimit = 5.5f;
		par.cornerSpeed = donor.cornerSpeed * 1.25f;
		par.turningRadius = donor.turningRadius * 1.7f;
		par.takeoffSpeed = donor.takeoffSpeed * 1.15f;
		par.takeoffDistance = donor.takeoffDistance * 1.35f;
		par.landingSpeed = donor.landingSpeed * 1.08f;
		par.approachSpeed = donor.approachSpeed * 1.08f;
		float maxSpeed = par.maxSpeed;
		par.maxSpeed = MiG31Plugin.EngineMaxSpeed;
		R($"maxSpeed: donor {maxSpeed:F0} -> {par.maxSpeed:F0} m/s; cornerSpeed {par.cornerSpeed:F0}");
		AssetReferenceLiveryData assetReference = donor.liveries.FirstOrDefault((Livery l) => l != null && l.assetReference != null)?.assetReference;
		List<Livery> list = new List<Livery>();
		for (int num = 0; num < Materials.SkinLabels.Length; num++)
		{
			list.Add(new Livery
			{
				name = Materials.SkinLabels[num],
				faction = GetFaction(Materials.SkinFactions[num]),
				assetReference = assetReference
			});
		}
		par.liveries = list;
		R(string.Format("liveries: {0} (3 neutral, 1 Boscali, 1 Primeva); faction lookup Boscali={1} Primeva={2}", list.Count, (Object)GetFaction("Boscali") != (Object)null, (Object)GetFaction("Primeva") != (Object)null));
	}

	private static Faction GetFaction(string name)
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Expected Obj, but got Unknown
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Expected Obj, but got Unknown
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0187: Expected Obj, but got Unknown
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Expected Obj, but got Unknown
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Expected Obj, but got Unknown
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Expected Obj, but got Unknown
		if (string.IsNullOrEmpty(name))
		{
			return null;
		}
		if (factionMap.TryGetValue(name, out var value))
		{
			return value;
		}
		Faction val = null;
		try
		{
			val = FactionRegistry.FactionFromName(name);
		}
		catch
		{
		}
		if ((Object)val == (Object)null)
		{
			try
			{
				val = GameAssets.i?.defaultFactions?.FirstOrDefault((Faction x) =>
				{
					//IL_0001: Unknown result type (might be due to invalid IL or missing references)
					//IL_000c: Expected Obj, but got Unknown
					return (Object)x != (Object)null && x.factionName == name;
				});
			}
			catch
			{
			}
		}
		if ((Object)val == (Object)null)
		{
			try
			{
				Encyclopedia i = Encyclopedia.i;
				if ((Object)i != (Object)null)
				{
					foreach (AircraftDefinition item in i.aircraft)
					{
						List<Livery> list = item?.aircraftParameters?.liveries;
						if (list == null)
						{
							continue;
						}
						foreach (Livery item2 in list)
						{
							if ((Object)(item2?.faction) != (Object)null && item2.faction.factionName == name)
							{
								val = item2.faction;
								break;
							}
						}
						if ((Object)val != (Object)null)
						{
							break;
						}
					}
				}
			}
			catch
			{
			}
		}
		if ((Object)val == (Object)null)
		{
			val = ScriptableObject.CreateInstance<Faction>();
			val.factionName = name;
			((Object)val).name = "MiG31_faction_" + name;
			R("   faction '" + name + "': synthesized (game object not resolvable at load)");
		}
		else
		{
			R("   faction '" + name + "': resolved from game");
		}
		factionMap[name] = val;
		return val;
	}

	private static void SetupCanopy(GameObject tpl)
	{
		Canopy[] componentsInChildren = tpl.GetComponentsInChildren<Canopy>(true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			if (!(Traverse.Create((object)componentsInChildren[i]).Field("canopyHinges").GetValue() is Array array))
			{
				continue;
			}
			foreach (object item in array)
			{
				if (item != null)
				{
					Set(item, "hingeAngle", 0f);
				}
			}
		}
		R("canopy fixed shut (opens only on ejection)");
	}

	private static void ApplyScale(GameObject tpl, LandingGear[] gears, float k)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Expected Obj, but got Unknown
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Expected Obj, but got Unknown
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		if (Mathf.Abs(k - 1f) < 0.001f)
		{
			return;
		}
		root.localScale = Vector3.one * k;
		foreach (LandingGear o in gears)
		{
			Mul(o, "suspensionTravel", k);
			Mul(o, "maxCompression", k);
			Mul(o, "wheelRadius", k);
			Mul(o, "extendedDrag", k * k);
		}
		MiG31Gear[] components = tpl.GetComponents<MiG31Gear>();
		for (int j = 0; j < components.Length; j++)
		{
			components[j].scale = k;
		}
		WeaponManager weaponManager = tpl.GetComponent<Aircraft>().weaponManager;
		HashSet<Transform> hashSet = new HashSet<Transform>();
		if ((Object)weaponManager != (Object)null)
		{
			HardpointSet[] hardpointSets = weaponManager.hardpointSets;
			for (int l = 0; l < hardpointSets.Length; l++)
			{
				foreach (Hardpoint hardpoint in hardpointSets[l].hardpoints)
				{
					if ((Object)(hardpoint?.transform) != (Object)null && hashSet.Add(hardpoint.transform))
					{
						hardpoint.transform.localScale = hardpoint.transform.localScale / k;
					}
				}
			}
		}
		R($"scaled x{k}");
	}
}
