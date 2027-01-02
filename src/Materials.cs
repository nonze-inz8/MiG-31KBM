using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MiG31;

internal class Materials
{
	private readonly Material[] m = new Material[17];

	public Material Needle;

	public Material Hub;

	public Material Yellow;

	public Material Hud;

	private readonly Dictionary<string, Material> screens = new Dictionary<string, Material>();

	private static Material screenT;

	private static Material plainT;

	private static Material litT;

	internal static bool GameSkin;

	internal static readonly string[] SkinNames = new string[5] { "Grey", "Splinter", "Dark", "Boscali", "Primeva" };

	internal static readonly string[] SkinLabels = new string[5] { "Grey", "Splinter Camo", "Dark Grey", "Boscali Blue-Grey", "Primeva Desert" };

	internal static readonly string[] SkinFactions = new string[5] { null, null, null, "Boscali", "Primeva" };

	private static readonly string[] SkinRes = new string[5] { "skin_b.jpg", "skin_splinter.jpg", "skin_dark.jpg", "skin_boscali.jpg", "skin_primeva.jpg" };

	private static readonly Texture2D[] skins = new Texture2D[SkinNames.Length];

	private static readonly bool[] skinTried = new bool[SkinNames.Length];

	private static Texture2D flatNormal;

	private static readonly Dictionary<string, Texture2D> factionSkins = new Dictionary<string, Texture2D>();

	public Material Cockpit => m[3];

	internal static Material ScreenTemplate => screenT;

	public Material Get(int i)
	{
		if (i < 0 || i >= m.Length || !((Object)(object)m[i] != (Object)null))
		{
			return m[0];
		}
		return m[i];
	}

	private static Material FindMat(GameObject tpl, params string[] names)
	{
		foreach (string text in names)
		{
			Renderer[] componentsInChildren = tpl.GetComponentsInChildren<Renderer>(true);
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				Material[] sharedMaterials = componentsInChildren[j].sharedMaterials;
				foreach (Material val in sharedMaterials)
				{
					if ((Object)(object)val != (Object)null && ((Object)val).name == text)
					{
						return val;
					}
				}
			}
		}
		return null;
	}

	private static Material Lit(Material template, string name, Texture b, Texture n, Texture ms, Color col, float metal, float smooth)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Expected Obj, but got Unknown
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Expected Obj, but got Unknown
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Expected Obj, but got Unknown
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		Material val = (((Object)(object)template != (Object)null) ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit")));
		((Object)val).name = name;
		val.SetColor("_BaseColor", col);
		val.SetColor("_Color", col);
		val.SetTexture("_BaseMap", b);
		val.SetTexture("_MainTex", b);
		if ((Object)(object)flatNormal == (Object)null)
		{
			flatNormal = new Texture2D(4, 4, (TextureFormat)4, false, true)
			{
				name = "mig31_flat_n"
			};
			Color32[] array = new Color32[16];
			for (int i = 0; i < 16; i++)
			{
				array[i] = new Color32((byte)128, (byte)128, byte.MaxValue, byte.MaxValue);
			}
			flatNormal.SetPixels32(array);
			flatNormal.Apply(false, true);
		}
		if (val.HasProperty("_BumpMap"))
		{
			val.SetTexture("_BumpMap", (Texture)(((object)n) ?? ((object)flatNormal)));
		}
		if (val.HasProperty("_MetallicGlossMap"))
		{
			val.SetTexture("_MetallicGlossMap", ms);
		}
		if (val.HasProperty("_OcclusionMap"))
		{
			val.SetTexture("_OcclusionMap", (Texture)(object)Texture2D.whiteTexture);
		}
		if (val.HasProperty("_EmissionColor"))
		{
			val.SetColor("_EmissionColor", Color.black);
		}
		val.SetFloat("_Metallic", metal);
		val.SetFloat("_Smoothness", smooth);
		val.SetFloat("_Glossiness", smooth);
		val.SetFloat("_GlossMapScale", smooth);
		val.SetFloat("_BumpScale", 1f);
		val.SetFloat("_OcclusionStrength", 1f);
		return val;
	}

	internal static Material Emissive(string name, Texture tex, Color baseCol, Color emission, float smooth)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Expected Obj, but got Unknown
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		Material val = ((!((Object)(object)screenT != (Object)null)) ? Lit(plainT ?? litT, name, null, null, null, baseCol, 0f, smooth) : new Material(screenT));
		((Object)val).name = name;
		val.SetColor("_BaseColor", baseCol);
		val.SetColor("_Color", baseCol);
		val.SetTexture("_BaseMap", (Texture)null);
		val.SetTexture("_MainTex", (Texture)null);
		val.SetTexture("_EmissionMap", (Texture)(((Object)(object)tex != (Object)null) ? ((object)tex) : ((object)Texture2D.whiteTexture)));
		val.SetColor("_EmissionColor", emission);
		val.SetFloat("_Smoothness", smooth);
		val.EnableKeyword("_EMISSION");
		return val;
	}

	public static Materials Create(GameObject tpl)
	{
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Expected Obj, but got Unknown
		//IL_0228: Unknown result type (might be due to invalid IL or missing references)
		//IL_026f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0333: Unknown result type (might be due to invalid IL or missing references)
		//IL_037a: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0493: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fb: Expected Obj, but got Unknown
		//IL_0411: Unknown result type (might be due to invalid IL or missing references)
		//IL_0416: Unknown result type (might be due to invalid IL or missing references)
		//IL_0422: Expected Obj, but got Unknown
		//IL_0444: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_053f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0575: Unknown result type (might be due to invalid IL or missing references)
		//IL_0589: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0613: Unknown result type (might be due to invalid IL or missing references)
		//IL_063d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0651: Unknown result type (might be due to invalid IL or missing references)
		//IL_067f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0693: Unknown result type (might be due to invalid IL or missing references)
		//IL_06cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_070b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0710: Unknown result type (might be due to invalid IL or missing references)
		//IL_071d: Expected Obj, but got Unknown
		//IL_0738: Unknown result type (might be due to invalid IL or missing references)
		//IL_075d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0799: Unknown result type (might be due to invalid IL or missing references)
		Materials materials = new Materials();
		Material val = FindMat(tpl, "Multirole1_skin");
		litT = FindMat(tpl, "Aircraft_wheels", "jet_mechanical");
		plainT = FindMat(tpl, "Multirole1_gear");
		Material val2 = FindMat(tpl, "multirole1_canopy");
		screenT = FindMat(tpl, "tacScreenDisplay");
		Builder.R($"materials: skin {(Object)(object)val != (Object)null} lit {(Object)(object)litT != (Object)null} plain {(Object)(object)plainT != (Object)null} glass {(Object)(object)val2 != (Object)null} screen {(Object)(object)screenT != (Object)null}");
		Texture2D val3 = Skin(0);
		Texture2D val4 = Tex("skin_n.jpg", lin: true);
		Texture2D val5 = Tex("skin_m.png", lin: true);
		GameSkin = (Object)(object)val != (Object)null;
		if (GameSkin)
		{
			Material val6 = new Material(val)
			{
				name = "MiG31_skin"
			};
			val6.SetTexture("_Basecolor", (Texture)(object)val3);
			val6.SetTexture("_Livery", (Texture)(object)val3);
			val6.SetTexture("_Normal", (Texture)(object)val4);
			val6.SetTexture("_Metallic", (Texture)(object)val5);
			val6.SetTexture("_AO", (Texture)(object)Texture2D.whiteTexture);
			val6.SetTexture("_BasecolorDmg", (Texture)(object)Tex("dmg_b.png", lin: false));
			val6.SetTexture("_NormalDmg", (Texture)(object)Tex("dmg_n.jpg", lin: true));
			val6.SetFloat("_HitPoints", 100f);
			materials.m[0] = val6;
		}
		else
		{
			materials.m[0] = Lit(litT, "MiG31_skin", (Texture)(object)val3, (Texture)(object)val4, (Texture)(object)val5, Color.white, 0f, 1f);
		}
		materials.m[1] = Lit(litT, "MiG31_structure", (Texture)(object)Tex("str_b.jpg", lin: false), (Texture)(object)Tex("str_n.jpg", lin: true), (Texture)(object)Tex("str_m.png", lin: true), Color.white, 0f, 1f);
		materials.m[2] = Lit(litT, "MiG31_internal", (Texture)(object)Tex("int_b.jpg", lin: false), (Texture)(object)Tex("int_n.jpg", lin: true), (Texture)(object)Tex("int_m.png", lin: true), Color.white, 0f, 1f);
		materials.m[3] = Lit(plainT ?? litT, "MiG31_cockpit", (Texture)(object)Tex("cockpit_b.jpg", lin: false), null, null, Color.white, 0f, 0.35f);
		materials.m[4] = Lit(litT, "MiG31_gear", (Texture)(object)Tex("gear_b.jpg", lin: false), (Texture)(object)Tex("gear_n.jpg", lin: true), (Texture)(object)Tex("gear_m.png", lin: true), Color.white, 0f, 1f);
		materials.m[5] = Lit(plainT ?? litT, "MiG31_chrome", null, null, null, new Color(0.78f, 0.8f, 0.82f), 1f, 0.88f);
		materials.m[6] = Lit(litT, "MiG31_wheel", (Texture)(object)Tex("wheel_b.jpg", lin: false), (Texture)(object)Tex("wheel_n.jpg", lin: true), (Texture)(object)Tex("wheel_m.png", lin: true), Color.white, 0f, 1f);
		materials.m[7] = Lit(litT, "MiG31_nozzle", (Texture)(object)Tex("noz_b.jpg", lin: false), (Texture)(object)Tex("noz_n.jpg", lin: true), (Texture)(object)Tex("noz_m.png", lin: true), Color.white, 0f, 1f);
		if ((Object)(object)val2 != (Object)null)
		{
			materials.m[8] = new Material(val2)
			{
				name = "MiG31_glass"
			};
			Lighten(materials.m[8]);
			materials.m[9] = new Material(val2)
			{
				name = "MiG31_hud_glass"
			};
			Color hudGlassCol = new Color(0.22f, 0.45f, 0.34f, 0.06f);
			if (materials.m[9].HasProperty("_BaseColor"))
			{
				materials.m[9].SetColor("_BaseColor", hudGlassCol);
			}
			materials.m[9].SetColor("_Color", hudGlassCol);
			materials.m[9].SetFloat("_Smoothness", 0.25f);
		}
		else
		{
			materials.m[8] = (materials.m[9] = Lit(plainT, "MiG31_glass", null, null, null, new Color(0.1f, 0.12f, 0.12f), 0f, 0.95f));
		}
		materials.m[10] = Emissive("MiG31_screen_off", (Texture)(object)Texture2D.blackTexture, Color.black, Color.black, 0.9f);
		materials.m[11] = Lit(plainT ?? litT, "MiG31_seat", (Texture)(object)Tex("seat_b.png", lin: false), null, null, Color.white, 0f, 0.3f);
		materials.m[12] = Lit(plainT ?? litT, "MiG31_cabin_blue", null, null, null, new Color(0.17f, 0.36f, 0.37f), 0f, 0.12f);
		materials.m[14] = Emissive("MiG31_lamp_red", (Texture)(object)Texture2D.whiteTexture, new Color(1f, 0.1f, 0.06f), new Color(3f, 0.2f, 0.1f), 0.6f);
		materials.m[15] = Emissive("MiG31_lamp_green", (Texture)(object)Texture2D.whiteTexture, new Color(0.1f, 1f, 0.3f), new Color(0.2f, 3f, 0.5f), 0.6f);
		materials.m[16] = Lit(plainT ?? litT, "MiG31_intake_duct", null, null, null, new Color(0.015f, 0.015f, 0.018f), 0.05f, 0.06f);
		materials.m[13] = Emissive("MiG31_lamp", (Texture)(object)Texture2D.whiteTexture, new Color(1f, 0.97f, 0.9f), new Color(2.2f, 2.1f, 1.9f), 0.6f);
		materials.Needle = Emissive("MiG31_needle", (Texture)(object)Texture2D.whiteTexture, new Color(0.93f, 0.93f, 0.9f), new Color(0.32f, 0.32f, 0.3f), 0.4f);
		materials.Yellow = Emissive("MiG31_lubber", (Texture)(object)Texture2D.whiteTexture, new Color(1f, 0.78f, 0.12f), new Color(0.3f, 0.22f, 0.03f), 0.4f);
		materials.Hub = Lit(plainT ?? litT, "MiG31_hub", null, null, null, new Color(0.13f, 0.13f, 0.13f), 0.3f, 0.5f);
		Material val7 = FindMat(tpl, "Multirole1_nozzle_glow");
		if ((Object)(object)val7 != (Object)null)
		{
			Material val8 = new Material(val7)
			{
				name = "MiG31_hud"
			};
			val8.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0f));
			val8.SetColor("_Color", new Color(0f, 0f, 0f, 0f));
			val8.SetTexture("_BaseMap", (Texture)null);
			val8.SetTexture("_MainTex", (Texture)null);
			val8.SetTexture("_EmissionMap", (Texture)(object)Texture2D.blackTexture);
			val8.SetColor("_EmissionColor", Color.white);
			val8.SetFloat("_SrcBlend", 5f);
			val8.SetFloat("_DstBlend", 10f);
			val8.SetFloat("_SrcBlendAlpha", 1f);
			val8.SetFloat("_DstBlendAlpha", 10f);
			val8.SetFloat("_ZWrite", 0f);
			val8.SetFloat("_Cull", 0f);
			val8.EnableKeyword("_EMISSION");
			val8.renderQueue = 3100;
			materials.Hud = val8;
		}
		return materials;
	}

	private static void Lighten(Material g)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		string[] array = new string[2] { "_BaseColor", "_Color" };
		foreach (string text in array)
		{
			if (g.HasProperty(text))
			{
				Color color = g.GetColor(text);
				g.SetColor(text, new Color(Mathf.Lerp(color.r, 0.85f, 0.6f), Mathf.Lerp(color.g, 0.9f, 0.6f), Mathf.Lerp(color.b, 0.95f, 0.6f), color.a * 0.45f));
			}
		}
	}

	public Material Screen(string name)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		if (!screens.TryGetValue(name, out var value))
		{
			value = Emissive("MiG31_" + name, (Texture)(object)Texture2D.blackTexture, Color.black, Color.white * 1.5f, 0.92f);
			screens[name] = value;
		}
		return value;
	}

	private static Texture2D Tex(string n, bool lin)
	{
		return Builder.Tex(n, lin);
	}

	internal static Texture2D Skin(int i)
	{
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Expected Obj, but got Unknown
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Expected Obj, but got Unknown
		if (i < 0 || i >= skins.Length)
		{
			i = 0;
		}
		if ((Object)(object)skins[i] != (Object)null || skinTried[i])
		{
			object obj = skins[i];
			if (obj == null)
			{
				if (i != 0)
				{
					return Skin(0);
				}
				obj = null;
			}
			return (Texture2D)obj;
		}
		skinTried[i] = true;
		try
		{
			List<string> list = new List<string>
			{
				"MiG31_Skin_" + SkinNames[i] + ".png",
				"MiG31_Skin_" + SkinNames[i] + ".jpg"
			};
			if (i == 0)
			{
				list.Add("MiG31_Skin.png");
				list.Add("MiG31_Skin.jpg");
			}
			foreach (string item in list)
			{
				string text = Path.Combine(MiG31Plugin.PluginDir, item);
				if (File.Exists(text))
				{
					MiG31Plugin.Log.LogInfo((object)("livery override " + text));
					skins[i] = Builder.Tex(File.ReadAllBytes(text), linear: false, "mig31_skin_" + SkinNames[i]);
					break;
				}
			}
			if ((Object)(object)skins[i] == (Object)null && Builder.HasRes(SkinRes[i]))
			{
				skins[i] = Builder.Tex(SkinRes[i], linear: false);
			}
		}
		catch (Exception ex)
		{
			MiG31Plugin.Log.LogWarning((object)("skin " + SkinNames[i] + ": " + ex.Message));
		}
		object obj2 = skins[i];
		if (obj2 == null)
		{
			if (i != 0)
			{
				return Skin(0);
			}
			obj2 = null;
		}
		return (Texture2D)obj2;
	}

	internal static Texture2D FactionSkin(string faction)
	{
		if (string.IsNullOrEmpty(faction))
		{
			return null;
		}
		if (factionSkins.TryGetValue(faction, out var value))
		{
			return value;
		}
		value = null;
		string[] array = new string[2] { ".png", ".jpg" };
		foreach (string text in array)
		{
			string path = Path.Combine(MiG31Plugin.PluginDir, "MiG31_Skin_" + faction + text);
			if (File.Exists(path))
			{
				try
				{
					value = Builder.Tex(File.ReadAllBytes(path), linear: false, "mig31_skin_" + faction);
				}
				catch (Exception ex)
				{
					MiG31Plugin.Log.LogWarning((object)ex.Message);
				}
				break;
			}
		}
		factionSkins[faction] = value;
		return value;
	}
}
