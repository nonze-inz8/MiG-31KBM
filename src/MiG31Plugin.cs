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
using Object = UnityEngine.Object;
using UnityEngine.UI;

namespace MiG31;

[BepInPlugin("mig31.foxhound", "MiG-31KBM Foxhound", "3.0.0")]
public class MiG31Plugin : BaseUnityPlugin
{
	public const string GUID = "mig31.foxhound";

	public const string VERSION = "3.0.0";

	public const string JsonKey = "MiG31_Foxhound";

	public const string DonorKey = "Multirole1";

	internal static ManualLogSource Log;

	internal static string PluginDir;

	internal const bool GameSkinShader = true;

	internal const bool Navigator = true;

	internal const bool Debris = true;

	internal const float ModelScale = 1.2f;

	internal const float MassScale = 1.4f;

	internal const float Agility = 0.84f;

	internal static float ThrustScale = 2.05f;

	internal static float DragScale = 0.82f;

	internal static float NozzleGlowRadius = 0.56f;

	internal static float NozzleGlowDepth = 0.1f;

	internal static float AltitudeThrust = 0.6f;

	internal static float EngineMaxSpeed = 820f;

	internal const float GLimit = 7.0f;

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
		Log = this.Logger;
		PluginDir = Path.GetDirectoryName(this.Info.Location);
		try
		{
			ThrustScale = this.Config.Bind<float>("Flight", "ThrustScale", 2.05f, "Engine thrust multiplier vs the KR-67 donor (0.5 .. 3.5)").Value;
			DragScale = this.Config.Bind<float>("Flight", "DragScale", 0.82f, "Airframe drag multiplier (lower = faster top speed, 0.4 .. 1.2)").Value;
			AltitudeThrust = this.Config.Bind<float>("Flight", "AltitudeThrustExponent", 0.6f, "Thrust lapse with altitude: 1 = donor, lower = engines keep more thrust high up").Value;
			NozzleGlowRadius = this.Config.Bind<float>("Visual", "NozzleGlowRadius", 0.56f, "Afterburner glow disc radius in metres (nozzle exit inner radius is ~0.55)").Value;
			NozzleGlowDepth = this.Config.Bind<float>("Visual", "NozzleGlowDepth", 0.1f, "How far inside the nozzle the glow disc sits (m)").Value;
			EngineMaxSpeed = this.Config.Bind<float>("Flight", "EngineMaxSpeed", 820f, "Speed (m/s) above which engine thrust fades out").Value;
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
		try
		{
			val.Patch(AccessTools.Method(typeof(Missile), "ServerFixedUpdate"), new HarmonyMethod(typeof(MiG31.Ordnance.KinzhalGuidance), "ServerFixedUpdatePrefix"));
			val.Patch(AccessTools.Method(typeof(OpticalSeekerCruiseMissile), "SlowChecks"), new HarmonyMethod(typeof(MiG31.Ordnance.KinzhalGuidance), "CruiseSlowChecksPrefix"));
			val.Patch(AccessTools.Method(typeof(Missile), "CalcRange"), new HarmonyMethod(typeof(MiG31.Ordnance.KinzhalGuidance), "CalcRangePrefix"));
		}
		catch (Exception ex)
		{
			Log.LogWarning((object)("KinzhalGuidance patch failed: " + ex));
		}
		Log.LogInfo((object)"MiG-31KBM Foxhound 3.0.0 ready");
	}

	private static void EncPostfix(Encyclopedia __instance)
	{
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
				if ((Object)(object)Def != (Object)null)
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
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Expected Obj, but got Unknown
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Expected Obj, but got Unknown
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Expected Obj, but got Unknown
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Expected Obj, but got Unknown
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)Def == (Object)null || (Object)(object)aircraft == (Object)null || (Object)(object)aircraft.GetAircraftParameters() != (Object)(object)Def.aircraftParameters)
			{
				return;
			}
			Sprite val = Builder.Silhouette();
			if (!((Object)(object)val == (Object)null))
			{
				Image value = Traverse.Create((object)__instance).Field("aircraftBackground").GetValue<Image>();
				if (!((Object)(object)value == (Object)null))
				{
					RectTransform rectTransform = ((Graphic)value).rectTransform;
					value.sprite = val;
					((Graphic)value).color = Color.white;
					value.type = Image.Type.Simple;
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
		try
		{
			Aircraft val = sgAircraft.Invoke(__instance);
			if ((Object)(object)val != (Object)null && (Object)(object)Def != (Object)null && (Object)(object)val.GetAircraftParameters() == (Object)(object)Def.aircraftParameters)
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
		if ((Object)(object)Template == (Object)null || (Object)(object)__instance == (Object)null || (Object)(object)((Component)__instance).gameObject != (Object)(object)Template)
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
		try
		{
			if ((Object)(object)Def == (Object)null || (Object)(object)Donor == (Object)null || (Object)(object)hangar == (Object)null)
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
			bool flag = array.Any((AircraftDefinition a) => (Object)(object)a != (Object)null && (Object)(object)a.aircraftParameters != (Object)null && a.aircraftParameters.takeoffDistance > 0f);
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
