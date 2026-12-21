using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace MiG31;

[BepInPlugin("mig31.foxhound", "MiG-31KBM Foxhound", "2.0.0")]
public class MiG31Plugin : BaseUnityPlugin
{
	public const string GUID = "mig31.foxhound";

	public const string VERSION = "2.0.0";

	public const string JsonKey = "MiG31_Foxhound";

	public const string DonorKey = "Multirole1";

	internal static ManualLogSource Log;

	internal static string PluginDir;

	internal const bool GameSkinShader = true;

	internal const bool Navigator = true;

	internal const bool Debris = true;

	internal const float ModelScale = 1.2f;

	internal const float MassScale = 1.4f;

	internal const float Agility = 0.76f;

	internal static float ThrustScale = 2.6f;

	internal static float DragScale = 0.72f;

	internal static float NozzleGlowRadius = 0.56f;

	internal static float NozzleGlowDepth = 0.1f;

	internal static float AltitudeThrust = 0.6f;

	internal static float EngineMaxSpeed = 860f;

	internal const float GLimit = 5.5f;

	internal const float FuelKg = 16350f;

	internal const float FuelScale = 1.4f;

	internal const float GearSpeed = 0.5f;

	internal const float DoorCloseDuration = 2.2f;

	internal const float DoorOpenDuration = 1f;

	internal const float RadarSize = 0.35f;

	internal const int RankRequired = 3;

	internal const bool WriteReport = true;

	internal static GameObject Template;

	internal static AircraftDefinition Def;

	internal static AircraftDefinition Donor;

	private static bool built;

	private static readonly AccessTools.FieldRef<Hangar, AircraftDefinition[]> hangarAircraft = AccessTools.FieldRefAccess<Hangar, AircraftDefinition[]>("availableAircraft");

	private static readonly string[] HeavyKeys = new string[2] { "FastBomber1", "Darkreach" };

	private static readonly HashSet<string> loggedHangars = new HashSet<string>();

	private static readonly StringBuilder hangarLog = new StringBuilder();

	private static readonly AccessTools.FieldRef<SpeedGauge, Aircraft> sgAircraft = AccessTools.FieldRefAccess<SpeedGauge, Aircraft>("aircraft");

	private static readonly AccessTools.FieldRef<SpeedGauge, float> sgOver = AccessTools.FieldRefAccess<SpeedGauge, float>("overspeedThreshold");

	private void Awake()
	{
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Expected Obj, but got Unknown
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Expected Obj, but got Unknown
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Expected Obj, but got Unknown
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fa: Expected Obj, but got Unknown
		//IL_0223: Unknown result type (might be due to invalid IL or missing references)
		//IL_0230: Expected Obj, but got Unknown
		//IL_0258: Unknown result type (might be due to invalid IL or missing references)
		//IL_0266: Expected Obj, but got Unknown
		Log = Logger;
		PluginDir = Path.GetDirectoryName(((BaseUnityPlugin)this).Info.Location);
		try
		{
			Path.Combine(Paths.ConfigPath, "mig31.foxhound.cfg");
			ThrustScale = ((BaseUnityPlugin)this).Config.Bind<float>("Flight", "ThrustScale", 2.6f, "Engine thrust multiplier vs the KR-67 donor (2.0 .. 3.5)").Value;
			DragScale = ((BaseUnityPlugin)this).Config.Bind<float>("Flight", "DragScale", 0.72f, "Airframe drag multiplier (lower = faster top speed, 0.4 .. 1.2)").Value;
			AltitudeThrust = ((BaseUnityPlugin)this).Config.Bind<float>("Flight", "AltitudeThrustExponent", 0.6f, "Thrust lapse with altitude: 1 = donor, lower = engines keep more thrust high up").Value;
			NozzleGlowRadius = ((BaseUnityPlugin)this).Config.Bind<float>("Visual", "NozzleGlowRadius", 0.56f, "Afterburner glow disc radius in metres (nozzle exit inner radius is ~0.55)").Value;
			NozzleGlowDepth = ((BaseUnityPlugin)this).Config.Bind<float>("Visual", "NozzleGlowDepth", 0.1f, "How far inside the nozzle the glow disc sits (m)").Value;
			EngineMaxSpeed = ((BaseUnityPlugin)this).Config.Bind<float>("Flight", "EngineMaxSpeed", 860f, "Speed (m/s) above which engine thrust fades out").Value;
		}
		catch
		{
		}
		Harmony val = new Harmony("mig31.foxhound");
		MethodInfo methodInfo = AccessTools.Method(typeof(Encyclopedia), "AfterLoad", Type.EmptyTypes, (Type[])null);
		HarmonyMethod val2 = new HarmonyMethod(typeof(MiG31Plugin), "EncPostfix", (Type[])null);
		val2.priority = 0;
		val2.after = new string[1] { "com.nikkorap.blueprinter" };
		val.Patch((MethodBase)methodInfo, (HarmonyMethod)null, val2, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
		val.Patch((MethodBase)AccessTools.Method(typeof(Unit), "GetPrefabMass", (Type[])null, (Type[])null), new HarmonyMethod(typeof(MiG31Plugin), "MassPrefix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
		val.Patch((MethodBase)AccessTools.Method(typeof(Airbase), "AddHangar", (Type[])null, (Type[])null), new HarmonyMethod(typeof(MiG31Plugin), "HangarPrefix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
		val.Patch((MethodBase)AccessTools.Method(typeof(StatusDisplay), "Initialize", (Type[])null, (Type[])null), (HarmonyMethod)null, new HarmonyMethod(typeof(MiG31Plugin), "StatusPostfix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
		val.Patch((MethodBase)AccessTools.Method(typeof(SpeedGauge), "Refresh", (Type[])null, (Type[])null), new HarmonyMethod(typeof(MiG31Plugin), "SpeedGaugePrefix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
		Log.LogInfo((object)"MiG-31KBM Foxhound 1.5.5 ready");
	}

	private static void EncPostfix(Encyclopedia __instance)
	{
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Expected Obj, but got Unknown
		if (built)
		{
			return;
		}
		built = true;
		try
		{
			DateTime now = DateTime.Now;
			Builder.Build(__instance);
			Log.LogInfo((object)$"MiG-31 built in {(DateTime.Now - now).TotalSeconds:F1} s");
		}
		catch (Exception ex)
		{
			Log.LogError((object)("MiG-31 build failed: " + ex));
			try
			{
				if ((Object)Def != (Object)null)
				{
					__instance.aircraft.Remove(Def);
					Encyclopedia.Lookup?.Remove("MiG31_Foxhound");
				}
			}
			catch
			{
			}
			Def = null;
		}
		finally
		{
			Builder.FlushReport();
		}
	}

	private static void StatusPostfix(StatusDisplay __instance, Aircraft aircraft)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Expected Obj, but got Unknown
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected Obj, but got Unknown
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Expected Obj, but got Unknown
		//IL_003f: Expected Obj, but got Unknown
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Expected Obj, but got Unknown
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Expected Obj, but got Unknown
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0237: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)Def == (Object)null || (Object)aircraft == (Object)null || (Object)aircraft.GetAircraftParameters() != (Object)Def.aircraftParameters)
			{
				return;
			}
			Sprite val = Builder.Silhouette();
			if (!((Object)val == (Object)null))
			{
				Image value = Traverse.Create((object)__instance).Field("aircraftBackground").GetValue<Image>();
				if (!((Object)value == (Object)null))
				{
					RectTransform rectTransform = ((Graphic)value).rectTransform;
					ManualLogSource log = Log;
					object[] array = new object[4];
					Sprite sprite = value.sprite;
					array[0] = (((Object)(object)sprite != (Object)null) ? ((Object)sprite).name : null);
					Sprite sprite2 = value.sprite;
					array[1] = (((Object)(object)sprite2 != (Object)null) ? ((object)sprite2.rect) : null);
					array[2] = value.type;
					array[3] = value.preserveAspect;
					string text = string.Format("[sil] sprite={0} rect={1} type={2} preserveAspect={3} ", array);
					string text2 = $"pos={rectTransform.anchoredPosition} size={rectTransform.sizeDelta} pivot={rectTransform.pivot} rot={((Transform)rectTransform).localEulerAngles} scale={((Transform)rectTransform).localScale} ";
					object[] array2 = new object[4] { rectTransform.anchorMin, rectTransform.anchorMax, null, null };
					Transform parent = ((Transform)rectTransform).parent;
					array2[2] = (((Object)(object)parent != (Object)null) ? ((Object)parent).name : null);
					Transform parent2 = ((Transform)rectTransform).parent;
					Transform val2 = ((parent2 is RectTransform) ? parent2 : null);
					array2[3] = (((Object)(object)val2 != (Object)null) ? ((object)val2.localEulerAngles) : null);
					log.LogInfo((object)(text + text2 + string.Format("aMin={0} aMax={1} parent={2} parentRot={3}", array2)));
					value.sprite = val;
					((Graphic)value).color = Color.white;
					value.type = UnityEngine.UI.Image.Type.Simple;
					value.preserveAspect = true;
					rectTransform.pivot = new Vector2(0.5f, 0.5f);
					((Transform)rectTransform).localRotation = Quaternion.identity;
					((Transform)rectTransform).localScale = Vector3.one;
				}
			}
		}
		catch (Exception ex)
		{
			Log.LogWarning((object)("silhouette: " + ex.Message));
		}
	}

	private static void SpeedGaugePrefix(SpeedGauge __instance)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Expected Obj, but got Unknown
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Expected Obj, but got Unknown
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Expected Obj, but got Unknown
		//IL_004c: Expected Obj, but got Unknown
		try
		{
			Aircraft val = sgAircraft.Invoke(__instance);
			if ((Object)val != (Object)null && (Object)Def != (Object)null && (Object)val.GetAircraftParameters() == (Object)Def.aircraftParameters)
			{
				sgOver.Invoke(__instance) = 1000f;
			}
		}
		catch
		{
		}
	}

	private static bool MassPrefix(Unit __instance, ref float __result)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Expected Obj, but got Unknown
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected Obj, but got Unknown
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected Obj, but got Unknown
		//IL_003a: Expected Obj, but got Unknown
		if ((Object)Template == (Object)null || (Object)__instance == (Object)null || (Object)((Component)__instance).gameObject != (Object)Template)
		{
			return true;
		}
		float num = 0f;
		UnitPart[] componentsInChildren = ((Component)__instance).GetComponentsInChildren<UnitPart>(true);
		foreach (UnitPart val in componentsInChildren)
		{
			num += val.GetMass();
		}
		__result = num;
		return false;
	}

	private static void HangarPrefix(Airbase __instance, Hangar hangar)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Expected Obj, but got Unknown
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Expected Obj, but got Unknown
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Expected Obj, but got Unknown
		try
		{
			if ((Object)Def == (Object)null || (Object)Donor == (Object)null || (Object)hangar == (Object)null)
			{
				return;
			}
			AircraftDefinition[] array = hangarAircraft.Invoke(hangar);
			if (array == null || Array.IndexOf(array, Def) >= 0)
			{
				return;
			}
			Unit attachedUnit = hangar.attachedUnit;
			string text = attachedUnit?.definition?.code ?? "";
			string text2 = attachedUnit?.definition?.jsonKey ?? "";
			string text3 = (((Object)hangar).name ?? "").Split(new string[1] { " (" }, 2, StringSplitOptions.None)[0];
			string text4 = (text2 + " " + text3).ToLowerInvariant();
			bool flag = array.Any((AircraftDefinition a) =>
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				//IL_000c: Expected Obj, but got Unknown
				//IL_0014: Unknown result type (might be due to invalid IL or missing references)
				//IL_001f: Expected Obj, but got Unknown
				return (Object)a != (Object)null && (Object)a.aircraftParameters != (Object)null && a.aircraftParameters.takeoffDistance > 0f;
			});
			int num;
			switch (text)
			{
			default:
				if (!(attachedUnit is Ship) && !text4.Contains("shelter") && !text4.Contains("revetment") && !text4.Contains("carrier") && !text4.Contains("helipad"))
				{
					num = (text4.Contains("small") ? 1 : 0);
					break;
				}
				goto case "HGR-H";
			case "HGR-H":
			case "REV":
			case "HPAD":
			case "SHP":
				num = 1;
				break;
			}
			bool flag2 = text == "HGR-M" || text4.Contains("hangar_med") || text4.Contains("medium") || text4.Contains("large") || text4.Contains("hangar_big") || text4.Contains("hangar_heavy");
			bool flag3 = ((num == 0) & flag2) && (flag || array.Length == 0);
			string item = text + "|" + text2 + "|" + text3;
			if (loggedHangars.Add(item))
			{
				hangarLog.AppendLine((flag3 ? "MIG-31 " : "  no  ") + " code=" + text + " unit=" + text2 + " hangar=" + text3 + " base=" + ((Object)__instance).name + " aircraft=[" + string.Join(",", from a in array.Where((AircraftDefinition a) =>
					{
						//IL_0001: Unknown result type (might be due to invalid IL or missing references)
						//IL_000c: Expected Obj, but got Unknown
						return (Object)a != (Object)null;
					})
					select ((UnitDefinition)a).jsonKey) + "]");
				try
				{
					File.WriteAllText(Path.Combine(Paths.BepInExRootPath, "MiG31_hangars.txt"), hangarLog.ToString());
				}
				catch
				{
				}
			}
			if (flag3)
			{
				hangarAircraft.Invoke(hangar) = CollectionExtensions.AddToArray<AircraftDefinition>(array, Def);
			}
		}
		catch (Exception ex)
		{
			Log.LogWarning((object)("hangar: " + ex.Message));
		}
	}
}
