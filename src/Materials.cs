using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MiG31;

internal class Materials
{
	private readonly Material[] m = new Material[16];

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
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Expected Obj, but got Unknown
		if (i < 0 || i >= m.Length || !((Object)m[i] != (Object)null))
		{
			return m[0];
		}
		return m[i];
	}

	private static Material FindMat(GameObject tpl, params string[] names)
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Expected Obj, but got Unknown
		foreach (string text in names)
		{
			Renderer[] componentsInChildren = tpl.GetComponentsInChildren<Renderer>(true);
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				Material[] sharedMaterials = componentsInChildren[j].sharedMaterials;
				foreach (Material val in sharedMaterials)
				{
					if ((Object)val != (Object)null && ((Object)val).name == text)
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
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Expected Obj, but got Unknown
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Expected Obj, but got Unknown
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Expected Obj, but got Unknown
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Expected Obj, but got Unknown
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Expected Obj, but got Unknown
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Expected Obj, but got Unknown
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		Material val = (((Object)template != (Object)null) ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit")));
		((Object)val).name = name;
		val.SetColor("_BaseColor", col);
		val.SetColor("_Color", col);
		val.SetTexture("_BaseMap", b);
		val.SetTexture("_MainTex", b);
		if ((Object)flatNormal == (Object)null)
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
			val.SetTexture("_OcclusionMap", (Texture)Texture2D.whiteTexture);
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
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Expected Obj, but got Unknown
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Expected Obj, but got Unknown
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Expected Obj, but got Unknown
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		Material val = ((!((Object)screenT != (Object)null)) ? Lit(plainT ?? litT, name, null, null, null, baseCol, 0f, smooth) : new Material(screenT));
		((Object)val).name = name;
		val.SetColor("_BaseColor", baseCol);
		val.SetColor("_Color", baseCol);
		val.SetTexture("_BaseMap", (Texture)null);
		val.SetTexture("_MainTex", (Texture)null);
		val.SetTexture("_EmissionMap", (Texture)(((Object)tex != (Object)null) ? ((object)tex) : ((object)Texture2D.whiteTexture)));
		val.SetColor("_EmissionColor", emission);
		val.SetFloat("_Smoothness", smooth);
		val.EnableKeyword("_EMISSION");
		return val;
	}

	public static Materials Create(GameObject tpl)
	{
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Expected Obj, but got Unknown
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Expected Obj, but got Unknown
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Expected Obj, but got Unknown
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Expected Obj, but got Unknown
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Expected Obj, but got Unknown
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Expected Obj, but got Unknown
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0231: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Expected Obj, but got Unknown
		//IL_0245: Expected Obj, but got Unknown
		//IL_0245: Expected Obj, but got Unknown
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Expected Obj, but got Unknown
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Expected Obj, but got Unknown
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Expected Obj, but got Unknown
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Expected Obj, but got Unknown
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Expected Obj, but got Unknown
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Expected Obj, but got Unknown
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Expected Obj, but got Unknown
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Expected Obj, but got Unknown
		//IL_0262: Unknown result type (might be due to invalid IL or missing references)
		//IL_0272: Unknown result type (might be due to invalid IL or missing references)
		//IL_0282: Unknown result type (might be due to invalid IL or missing references)
		//IL_0287: Unknown result type (might be due to invalid IL or missing references)
		//IL_029b: Expected Obj, but got Unknown
		//IL_029b: Expected Obj, but got Unknown
		//IL_029b: Expected Obj, but got Unknown
		//IL_02b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f1: Expected Obj, but got Unknown
		//IL_02f1: Expected Obj, but got Unknown
		//IL_02f1: Expected Obj, but got Unknown
		//IL_0317: Unknown result type (might be due to invalid IL or missing references)
		//IL_031e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0332: Expected Obj, but got Unknown
		//IL_034f: Unknown result type (might be due to invalid IL or missing references)
		//IL_035f: Unknown result type (might be due to invalid IL or missing references)
		//IL_036f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0374: Unknown result type (might be due to invalid IL or missing references)
		//IL_0388: Expected Obj, but got Unknown
		//IL_0388: Expected Obj, but got Unknown
		//IL_0388: Expected Obj, but got Unknown
		//IL_03b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0406: Unknown result type (might be due to invalid IL or missing references)
		//IL_040b: Unknown result type (might be due to invalid IL or missing references)
		//IL_041f: Expected Obj, but got Unknown
		//IL_041f: Expected Obj, but got Unknown
		//IL_041f: Expected Obj, but got Unknown
		//IL_043c: Unknown result type (might be due to invalid IL or missing references)
		//IL_044c: Unknown result type (might be due to invalid IL or missing references)
		//IL_045c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0461: Unknown result type (might be due to invalid IL or missing references)
		//IL_0475: Expected Obj, but got Unknown
		//IL_0475: Expected Obj, but got Unknown
		//IL_0475: Expected Obj, but got Unknown
		//IL_0477: Unknown result type (might be due to invalid IL or missing references)
		//IL_0482: Expected Obj, but got Unknown
		//IL_0538: Unknown result type (might be due to invalid IL or missing references)
		//IL_048f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0494: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a0: Expected Obj, but got Unknown
		//IL_04b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c7: Expected Obj, but got Unknown
		//IL_04e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0565: Unknown result type (might be due to invalid IL or missing references)
		//IL_056a: Unknown result type (might be due to invalid IL or missing references)
		//IL_056f: Unknown result type (might be due to invalid IL or missing references)
		//IL_057e: Expected Obj, but got Unknown
		//IL_05a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c0: Expected Obj, but got Unknown
		//IL_05ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0615: Unknown result type (might be due to invalid IL or missing references)
		//IL_0629: Unknown result type (might be due to invalid IL or missing references)
		//IL_063d: Unknown result type (might be due to invalid IL or missing references)
		//IL_064c: Expected Obj, but got Unknown
		//IL_065f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0673: Unknown result type (might be due to invalid IL or missing references)
		//IL_0687: Unknown result type (might be due to invalid IL or missing references)
		//IL_0696: Expected Obj, but got Unknown
		//IL_06a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_06bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_06d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e0: Expected Obj, but got Unknown
		//IL_06ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0700: Unknown result type (might be due to invalid IL or missing references)
		//IL_0714: Unknown result type (might be due to invalid IL or missing references)
		//IL_0723: Expected Obj, but got Unknown
		//IL_0733: Unknown result type (might be due to invalid IL or missing references)
		//IL_0747: Unknown result type (might be due to invalid IL or missing references)
		//IL_075b: Unknown result type (might be due to invalid IL or missing references)
		//IL_076a: Expected Obj, but got Unknown
		//IL_0795: Unknown result type (might be due to invalid IL or missing references)
		//IL_07c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_07d1: Expected Obj, but got Unknown
		//IL_07d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_07dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ea: Expected Obj, but got Unknown
		//IL_0805: Unknown result type (might be due to invalid IL or missing references)
		//IL_082a: Unknown result type (might be due to invalid IL or missing references)
		//IL_085a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0864: Expected Obj, but got Unknown
		//IL_086b: Unknown result type (might be due to invalid IL or missing references)
		Materials materials = new Materials();
		Material val = FindMat(tpl, "Multirole1_skin");
		litT = FindMat(tpl, "Aircraft_wheels", "jet_mechanical");
		plainT = FindMat(tpl, "Multirole1_gear");
		Material val2 = FindMat(tpl, "multirole1_canopy");
		screenT = FindMat(tpl, "tacScreenDisplay");
		Builder.R($"materials: skin {(Object)val != (Object)null} lit {(Object)litT != (Object)null} plain {(Object)plainT != (Object)null} glass {(Object)val2 != (Object)null} screen {(Object)screenT != (Object)null}");
		Texture2D val3 = Skin(0);
		Texture2D val4 = Tex("skin_n.jpg", lin: true);
		Texture2D val5 = Tex("skin_m.png", lin: true);
		GameSkin = (Object)val != (Object)null;
		if (GameSkin)
		{
			Material val6 = new Material(val)
			{
				name = "MiG31_skin"
			};
			val6.SetTexture("_Basecolor", (Texture)val3);
			val6.SetTexture("_Livery", (Texture)val3);
			val6.SetTexture("_Normal", (Texture)val4);
			val6.SetTexture("_Metallic", (Texture)val5);
			val6.SetTexture("_AO", (Texture)Texture2D.whiteTexture);
			val6.SetTexture("_BasecolorDmg", (Texture)Tex("dmg_b.png", lin: false));
			val6.SetTexture("_NormalDmg", (Texture)Tex("dmg_n.jpg", lin: true));
			val6.SetFloat("_HitPoints", 100f);
			materials.m[0] = val6;
		}
		else
		{
			materials.m[0] = Lit(litT, "MiG31_skin", (Texture)val3, (Texture)val4, (Texture)val5, Color.white, 0f, 1f);
		}
		materials.m[1] = Lit(litT, "MiG31_structure", (Texture)Tex("str_b.jpg", lin: false), (Texture)Tex("str_n.jpg", lin: true), (Texture)Tex("str_m.png", lin: true), Color.white, 0f, 1f);
		materials.m[2] = Lit(litT, "MiG31_internal", (Texture)Tex("int_b.jpg", lin: false), (Texture)Tex("int_n.jpg", lin: true), (Texture)Tex("int_m.png", lin: true), Color.white, 0f, 1f);
		materials.m[3] = Lit(plainT ?? litT, "MiG31_cockpit", (Texture)Tex("cockpit_b.jpg", lin: false), null, null, Color.white, 0f, 0.35f);
		materials.m[4] = Lit(litT, "MiG31_gear", (Texture)Tex("gear_b.jpg", lin: false), (Texture)Tex("gear_n.jpg", lin: true), (Texture)Tex("gear_m.png", lin: true), Color.white, 0f, 1f);
		materials.m[5] = Lit(plainT ?? litT, "MiG31_chrome", null, null, null, new Color(0.78f, 0.8f, 0.82f), 1f, 0.88f);
		materials.m[6] = Lit(litT, "MiG31_wheel", (Texture)Tex("wheel_b.jpg", lin: false), (Texture)Tex("wheel_n.jpg", lin: true), (Texture)Tex("wheel_m.png", lin: true), Color.white, 0f, 1f);
		materials.m[7] = Lit(litT, "MiG31_nozzle", (Texture)Tex("noz_b.jpg", lin: false), (Texture)Tex("noz_n.jpg", lin: true), (Texture)Tex("noz_m.png", lin: true), Color.white, 0f, 1f);
		if ((Object)val2 != (Object)null)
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
			materials.m[9].SetColor("_Color", new Color(0.22f, 0.4f, 0.32f, 0.1f));
			materials.m[9].SetFloat("_Smoothness", 0.55f);
		}
		else
		{
			materials.m[8] = (materials.m[9] = Lit(plainT, "MiG31_glass", null, null, null, new Color(0.1f, 0.12f, 0.12f), 0f, 0.95f));
		}
		materials.m[10] = Emissive("MiG31_screen_off", (Texture)Texture2D.blackTexture, Color.black, Color.black, 0.9f);
		materials.m[11] = Lit(plainT ?? litT, "MiG31_seat", (Texture)Tex("seat_b.png", lin: false), null, null, Color.white, 0f, 0.3f);
		materials.m[12] = Lit(plainT ?? litT, "MiG31_cabin_blue", null, null, null, new Color(0.17f, 0.36f, 0.37f), 0f, 0.12f);
		materials.m[14] = Emissive("MiG31_lamp_red", (Texture)Texture2D.whiteTexture, new Color(1f, 0.1f, 0.06f), new Color(3f, 0.2f, 0.1f), 0.6f);
		materials.m[15] = Emissive("MiG31_lamp_green", (Texture)Texture2D.whiteTexture, new Color(0.1f, 1f, 0.3f), new Color(0.2f, 3f, 0.5f), 0.6f);
		materials.m[13] = Emissive("MiG31_lamp", (Texture)Texture2D.whiteTexture, new Color(1f, 0.97f, 0.9f), new Color(2.2f, 2.1f, 1.9f), 0.6f);
		materials.Needle = Emissive("MiG31_needle", (Texture)Texture2D.whiteTexture, new Color(0.93f, 0.93f, 0.9f), new Color(0.32f, 0.32f, 0.3f), 0.4f);
		materials.Yellow = Emissive("MiG31_lubber", (Texture)Texture2D.whiteTexture, new Color(1f, 0.78f, 0.12f), new Color(0.3f, 0.22f, 0.03f), 0.4f);
		materials.Hub = Lit(plainT ?? litT, "MiG31_hub", null, null, null, new Color(0.13f, 0.13f, 0.13f), 0.3f, 0.5f);
		Material val7 = FindMat(tpl, "Multirole1_nozzle_glow");
		if ((Object)val7 != (Object)null)
		{
			Material val8 = new Material(val7)
			{
				name = "MiG31_hud"
			};
			val8.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0f));
			val8.SetColor("_Color", new Color(0f, 0f, 0f, 0f));
			val8.SetTexture("_BaseMap", (Texture)null);
			val8.SetTexture("_MainTex", (Texture)null);
			val8.SetTexture("_EmissionMap", (Texture)Texture2D.blackTexture);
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
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Expected Obj, but got Unknown
		if (!screens.TryGetValue(name, out var value))
		{
			value = Emissive("MiG31_" + name, (Texture)Texture2D.blackTexture, Color.black, Color.white * 1.5f, 0.92f);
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
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected Obj, but got Unknown
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ac: Expected Obj, but got Unknown
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Expected Obj, but got Unknown
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Expected Obj, but got Unknown
		if (i < 0 || i >= skins.Length)
		{
			i = 0;
		}
		if ((Object)skins[i] != (Object)null || skinTried[i])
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
			if ((Object)skins[i] == (Object)null && Builder.HasRes(SkinRes[i]))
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
