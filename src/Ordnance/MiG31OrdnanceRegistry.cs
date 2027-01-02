using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Mirage;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MiG31.Ordnance;

internal static class MiG31OrdnanceRegistry
{
	public enum Archetype
	{
		A2A_ARH,
		A2A_IR,
		A2A_SARH,
		SEAD_ARM,
		AShM,
		Hypersonic,
		GlideBomb,
		DropTank
	}

	public sealed class WeaponSpec
	{
		public string mountKey;
		public string iconKey;
		public string displayName;
		public string shortName;
		public string description;
		public string weaponPrefabName;
		public string rackPrefabName;
		public int count;
		public float unitMassKg;
		public float rackMassKg;
		public float blastYield;
		public float pierceDamage;
		public float maxSpeedMs;
		public float thrust;
		public float burnTime;
		public float fuelMass;
		public float gLimit;
		public float drag;
		public float ssDrag;
		public float cost;
		public float minRange;
		public float maxRange;
		public float maxAlt;
		public float maxTargetSpeed;
		public float loftAmount;
		public float cruiseAlt;
		public float directY;
		public bool lineOfSight;
		public Archetype arch;
	}

	public static readonly Dictionary<string, WeaponMount> Mounts = new Dictionary<string, WeaponMount>(StringComparer.OrdinalIgnoreCase);
	public static readonly Dictionary<string, MissileDefinition> Missiles = new Dictionary<string, MissileDefinition>(StringComparer.OrdinalIgnoreCase);
	private static readonly HashSet<int> UsedHashes = new HashSet<int>();
	private static OrdnancePack _pack;
	private static bool _built;

	private static readonly WeaponSpec[] Specs = new WeaponSpec[]
	{
		// MiG-31KBM exclusive centerline hypersonic aero-ballistic missile (C1 pylon direct mount)
		new WeaponSpec {
			mountKey = "ru_ord_kh47m2_kinzhal", iconKey = "kh47m2",
			displayName = "Kh-47M2 Kinzhal", shortName = "Kinzhal",
			description = "Air-launched hypersonic aero-ballistic missile (9-S-7760) built exclusively for the MiG-31KBM centerline pylon. Accelerates to Mach 7+ on a smooth aero-ballistic lofted trajectory before diving steeply onto hardened bunkers, radar sites, airbases, and capital ships with a massive 950 kg penetrator warhead.",
			weaponPrefabName = "RU_Kh47M2_Kinzhal", rackPrefabName = null, count = 1, directY = 0.06f,
			unitMassKg = 4300f, rackMassKg = 0f, blastYield = 950f, pierceDamage = 3200f,
			maxSpeedMs = 2200f, thrust = 95000f, burnTime = 45f, fuelMass = 1800f, gLimit = 25f,
			drag = 0.075f, ssDrag = 0.030f, cost = 120f,
			minRange = 3000f, maxRange = 220000f, maxAlt = 25000f, maxTargetSpeed = 60f, cruiseAlt = 4200f,
			arch = Archetype.Hypersonic
		},
		// Long-range interceptors (flush semi-recessed on MiG-31 belly L1/R1 & L2/R2)
		new WeaponSpec {
			mountKey = "ru_ord_r37m", iconKey = "r37m",
			displayName = "R-37M", shortName = "R-37M",
			description = "Ultra-long-range hypersonic active-radar air-to-air interceptor missile (RVV-BD, Mach 6). Designed to destroy AWACS, tankers, bombers, and high-altitude fighters at standoff ranges up to 140 km. Mounted semi-recessed flush against the MiG-31 belly stations with folding tail fins.",
			weaponPrefabName = "RU_R37M", rackPrefabName = null, count = 1, directY = 0.04f,
			unitMassKg = 510f, rackMassKg = 35f, blastYield = 95f, pierceDamage = 220f,
			maxSpeedMs = 2040f, thrust = 56000f, burnTime = 14f, fuelMass = 215f, gLimit = 20f,
			drag = 0.050f, ssDrag = 0.085f, cost = 30f,
			minRange = 6000f, maxRange = 140000f, maxAlt = 28000f, maxTargetSpeed = 1200f, loftAmount = 0.35f,
			arch = Archetype.A2A_ARH
		},
		new WeaponSpec {
			mountKey = "ru_ord_r33s", iconKey = "r33s",
			displayName = "R-33S", shortName = "R-33S",
			description = "Classic MiG-31 long-range semi-active radar interceptor missile (Mach 4.5). Features a heavy 75 kg proximity fragmentation warhead capable of downing large bombers and cruise missiles at up to 90 km. Carried semi-recessed flush under the fuselage for minimal supersonic drag.",
			weaponPrefabName = "RU_R33_R33S", rackPrefabName = null, count = 1, directY = 0.04f,
			unitMassKg = 490f, rackMassKg = 35f, blastYield = 75f, pierceDamage = 180f,
			maxSpeedMs = 1530f, thrust = 48000f, burnTime = 11f, fuelMass = 190f, gLimit = 18f,
			drag = 0.055f, ssDrag = 0.105f, cost = 22f,
			minRange = 4000f, maxRange = 90000f, maxAlt = 26000f, maxTargetSpeed = 1000f, loftAmount = 0.28f,
			arch = Archetype.A2A_SARH
		},
		new WeaponSpec {
			mountKey = "ru_ord_r40rd", iconKey = "r40rd",
			displayName = "R-40RD", shortName = "R-40RD",
			description = "Heavy high-altitude long-range semi-active radar missile (Mach 4.5) originally developed for the MiG-25/31 interceptors. Its massive 100 kg blast-fragmentation warhead easily destroys bombers, transports, and high-flying targets at ranges up to 65 km.",
			weaponPrefabName = "RU_R40RD", rackPrefabName = "RU_Rack_APU84_46_1x", count = 1,
			unitMassKg = 461f, rackMassKg = 68f, blastYield = 100f, pierceDamage = 200f,
			maxSpeedMs = 1530f, thrust = 45000f, burnTime = 9.5f, fuelMass = 180f, gLimit = 16f,
			drag = 0.065f, ssDrag = 0.115f, cost = 16f,
			minRange = 3000f, maxRange = 65000f, maxAlt = 27000f, maxTargetSpeed = 1000f, loftAmount = 0.22f,
			arch = Archetype.A2A_SARH
		},
		new WeaponSpec {
			mountKey = "ru_ord_r40td", iconKey = "r40td",
			displayName = "R-40TD", shortName = "R-40TD",
			description = "Passive infrared variant of the heavy high-altitude R-40 interceptor missile (Mach 4.5). Enables silent, radar-warning-free engagements against supersonic bombers and high-altitude fighters out to 50 km with a devastating 100 kg warhead.",
			weaponPrefabName = "RU_R40TD", rackPrefabName = "RU_Rack_APU84_46_1x", count = 1,
			unitMassKg = 450f, rackMassKg = 68f, blastYield = 100f, pierceDamage = 200f,
			maxSpeedMs = 1530f, thrust = 45000f, burnTime = 9.5f, fuelMass = 180f, gLimit = 16f,
			drag = 0.065f, ssDrag = 0.115f, cost = 16f,
			minRange = 2000f, maxRange = 50000f, maxAlt = 27000f, maxTargetSpeed = 950f, lineOfSight = true,
			arch = Archetype.A2A_IR
		},
		new WeaponSpec {
			mountKey = "ru_ord_r60m_2x", iconKey = "r60m",
			displayName = "2x R-60M", shortName = "2xR-60M",
			description = "Twin lightweight all-aspect infrared dogfight missiles mounted on an APU-60-2M dual rail. Fast-reacting, agile short-range self-defense weapon ideal for snapping off close-range shots against helicopters and fighters inside 8 km.",
			weaponPrefabName = "RU_R60M", rackPrefabName = "RU_Rack_APU60_2M_2x", count = 2,
			unitMassKg = 43.5f, rackMassKg = 34f, blastYield = 16f, pierceDamage = 60f,
			maxSpeedMs = 820f, thrust = 11500f, burnTime = 3.5f, fuelMass = 15f, gLimit = 32f,
			drag = 0.032f, ssDrag = 0.19f, cost = 5f,
			minRange = 300f, maxRange = 8000f, maxAlt = 18000f, maxTargetSpeed = 750f, lineOfSight = true,
			arch = Archetype.A2A_IR
		},
		// Shared canonical Russian weapons (deduplicated with Su-34 when both mods are installed)
		new WeaponSpec {
			mountKey = "ru_ord_r77_1", iconKey = "r77_1",
			displayName = "R-77-1", shortName = "R-77-1",
			description = "Modern medium-range active-radar air-to-air missile (RVV-SD) featuring deployable lattice tail fins for exceptional agility. Fire-and-forget seeker with home-on-jam capability and midcourse datalink, effective against agile fighters out to 65 km at Mach 4.",
			weaponPrefabName = "RU_R77_1", rackPrefabName = "RU_Rack_AKU170_1x", count = 1,
			unitMassKg = 190f, rackMassKg = 42f, blastYield = 38f, pierceDamage = 130f,
			maxSpeedMs = 1360f, thrust = 29000f, burnTime = 8.0f, fuelMass = 72f, gLimit = 38f,
			drag = 0.038f, ssDrag = 0.105f, cost = 12f,
			minRange = 1200f, maxRange = 65000f, maxAlt = 24000f, maxTargetSpeed = 1000f, loftAmount = 0.25f,
			arch = Archetype.A2A_ARH
		},
		new WeaponSpec {
			mountKey = "ru_ord_r73", iconKey = "r73",
			displayName = "R-73 / R-74M", shortName = "R-73",
			description = "Premier high-off-boresight infrared dogfight missile with thrust-vectoring agility up to 45G. Strong flare rejection and rapid close-in lock make it lethal in turning fights and point-defense intercepts inside 18 km.",
			weaponPrefabName = "RU_R73_R74M", rackPrefabName = "RU_Rack_APU73_1x", count = 1,
			unitMassKg = 105f, rackMassKg = 28f, blastYield = 24f, pierceDamage = 85f,
			maxSpeedMs = 880f, thrust = 18500f, burnTime = 5.0f, fuelMass = 36f, gLimit = 45f,
			drag = 0.028f, ssDrag = 0.16f, cost = 6f,
			minRange = 300f, maxRange = 18000f, maxAlt = 20000f, maxTargetSpeed = 850f, lineOfSight = true,
			arch = Archetype.A2A_IR
		},
		new WeaponSpec {
			mountKey = "ru_ord_kh31p", iconKey = "kh31p",
			displayName = "Kh-31P", shortName = "Kh-31P",
			description = "Supersonic ramjet-powered anti-radiation missile (SEAD, Mach 3.4) designed to suppress long-range SAM batteries and radar stations. Lofts toward emitting threats at up to 85 km with a 140 kg warhead that easily penetrates radar shelters.",
			weaponPrefabName = "RU_Kh31P", rackPrefabName = "RU_Rack_AKU58_1x", count = 1,
			unitMassKg = 600f, rackMassKg = 95f, blastYield = 140f, pierceDamage = 320f,
			maxSpeedMs = 1150f, thrust = 42000f, burnTime = 16f, fuelMass = 210f, gLimit = 20f,
			drag = 0.065f, ssDrag = 0.095f, cost = 20f,
			minRange = 5000f, maxRange = 85000f, maxAlt = 15000f, maxTargetSpeed = 120f, loftAmount = 0.25f,
			arch = Archetype.SEAD_ARM
		},
		new WeaponSpec {
			mountKey = "ru_ord_kh31a", iconKey = "kh31a",
			displayName = "Kh-31A", shortName = "Kh-31A",
			description = "Supersonic sea-skimming ramjet anti-ship missile (Mach 3.1) built to defeat modern naval air defenses. Cruises 15 m above the waves before striking corvettes, frigates, and destroyers with a high-velocity 240 kg armor-piercing warhead.",
			weaponPrefabName = "RU_Kh31A", rackPrefabName = "RU_Rack_AKU58_1x", count = 1,
			unitMassKg = 610f, rackMassKg = 95f, blastYield = 240f, pierceDamage = 550f,
			maxSpeedMs = 1080f, thrust = 41000f, burnTime = 16f, fuelMass = 210f, gLimit = 18f,
			drag = 0.065f, ssDrag = 0.095f, cost = 22f,
			minRange = 4500f, maxRange = 70000f, maxAlt = 12000f, maxTargetSpeed = 40f, cruiseAlt = 15f,
			arch = Archetype.AShM
		},
		new WeaponSpec {
			mountKey = "ru_ord_kh58ushk", iconKey = "kh58ushk",
			displayName = "Kh-58UShK", shortName = "Kh-58U",
			description = "Long-range folding-fin anti-radiation missile (Mach 3.6) for standoff suppression of heavy air defense networks. Carries a potent 210 kg warhead out to 110 km, striking radars well before entering their engagement envelope.",
			weaponPrefabName = "RU_Kh58UShK", rackPrefabName = "RU_Rack_AKU58_1x", count = 1,
			unitMassKg = 650f, rackMassKg = 95f, blastYield = 210f, pierceDamage = 420f,
			maxSpeedMs = 1220f, thrust = 46000f, burnTime = 18f, fuelMass = 235f, gLimit = 16f,
			drag = 0.060f, ssDrag = 0.090f, cost = 24f,
			minRange = 6000f, maxRange = 110000f, maxAlt = 16000f, maxTargetSpeed = 100f, loftAmount = 0.30f,
			arch = Archetype.SEAD_ARM
		},
		new WeaponSpec {
			mountKey = "ru_ord_kab1500kr", iconKey = "kab1500kr",
			displayName = "KAB-1500Kr", shortName = "KAB-1500",
			description = "Heavy 1500 kg TV-guided precision bunker-buster bomb on BD4-USK. Features a hardened concrete-penetrating casing with massive blast and armor-piercing damage, ideal for reinforced command bunkers, bridges, and naval vessels.",
			weaponPrefabName = "RU_KAB1500Kr", rackPrefabName = "RU_Rack_BD4_USK_1x", count = 1,
			unitMassKg = 1525f, rackMassKg = 85f, blastYield = 1900f, pierceDamage = 2200f,
			maxSpeedMs = 310f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 5f,
			drag = 0.075f, ssDrag = 0.28f, cost = 24f,
			minRange = 1000f, maxRange = 16000f, maxAlt = 14000f, maxTargetSpeed = 35f, lineOfSight = true,
			arch = Archetype.GlideBomb
		},
		new WeaponSpec {
			mountKey = "ru_ord_ptb2500", iconKey = "ptb2500",
			displayName = "PTB-2500 Fuel Tank", shortName = "PTB-2500",
			description = "2500 L external jettisonable drop fuel tank for extended MiG-31KBM combat air patrols and deep supersonic intercept profiles. Can be dropped before entering high-G air combat.",
			weaponPrefabName = "RU_PTB2500", rackPrefabName = null, count = 1,
			unitMassKg = 2150f, rackMassKg = 0f, blastYield = 0f, pierceDamage = 0f,
			maxSpeedMs = 0f, thrust = 0f, burnTime = 0f, fuelMass = 0f, gLimit = 0f,
			drag = 0.042f, ssDrag = 0f, cost = 2f,
			arch = Archetype.DropTank
		},
		// Shared multi-rack A2A mounts (AKD-170 2x & MBD3 3x, deduplicated with Su-34)
		new WeaponSpec {
			mountKey = "ru_ord_r77_1_2x", iconKey = "r77_1",
			displayName = "2x R-77-1", shortName = "2xR-77-1",
			description = "Twin medium-range active-radar air-to-air missiles (RVV-SD) on an AKD-170 twin launch adapter. Doubles BVR firepower per pylon with fire-and-forget active seekers and lattice fins.",
			weaponPrefabName = "RU_R77_1", rackPrefabName = "RU_Rack_AKD170_2x", count = 2,
			unitMassKg = 190f, rackMassKg = 78f, blastYield = 38f, pierceDamage = 130f,
			maxSpeedMs = 1360f, thrust = 29000f, burnTime = 8.0f, fuelMass = 72f, gLimit = 38f,
			drag = 0.062f, ssDrag = 0.105f, cost = 12f,
			minRange = 1200f, maxRange = 65000f, maxAlt = 24000f, maxTargetSpeed = 1000f, loftAmount = 0.25f,
			arch = Archetype.A2A_ARH
		},
		new WeaponSpec {
			mountKey = "ru_ord_r77_1_3x", iconKey = "r77_1",
			displayName = "3x R-77-1", shortName = "3xR-77-1",
			description = "Triple medium-range active-radar air-to-air missiles (RVV-SD) on a heavy MBD3 triple ejector rack. Massive BVR salvo capacity for inner wing and fuselage stations.",
			weaponPrefabName = "RU_R77_1", rackPrefabName = "RU_Rack_MBD3_3x", count = 3,
			unitMassKg = 190f, rackMassKg = 115f, blastYield = 38f, pierceDamage = 130f,
			maxSpeedMs = 1360f, thrust = 29000f, burnTime = 8.0f, fuelMass = 72f, gLimit = 38f,
			drag = 0.088f, ssDrag = 0.105f, cost = 12f,
			minRange = 1200f, maxRange = 65000f, maxAlt = 24000f, maxTargetSpeed = 1000f, loftAmount = 0.25f,
			arch = Archetype.A2A_ARH
		},
		new WeaponSpec {
			mountKey = "ru_ord_r73_2x", iconKey = "r73",
			displayName = "2x R-73 / R-74M", shortName = "2xR-73",
			description = "Twin high-off-boresight infrared dogfight missiles on an AKD-170 dual adapter. Lethal close-in self-defense pairing with thrust-vectoring 45G agility.",
			weaponPrefabName = "RU_R73_R74M", rackPrefabName = "RU_Rack_AKD170_2x", count = 2,
			unitMassKg = 105f, rackMassKg = 68f, blastYield = 24f, pierceDamage = 85f,
			maxSpeedMs = 880f, thrust = 18500f, burnTime = 5.0f, fuelMass = 36f, gLimit = 45f,
			drag = 0.048f, ssDrag = 0.16f, cost = 6f,
			minRange = 300f, maxRange = 18000f, maxAlt = 20000f, maxTargetSpeed = 850f, lineOfSight = true,
			arch = Archetype.A2A_IR
		},
	};

	public static void EnsureRegistered(Encyclopedia enc)
	{
		if (_built || enc == null) return;
		_built = true;

		_pack = OrdnancePack.Load();
		if (_pack == null)
		{
			Builder.R("!! MiG31.Ordnance: pack failed to load");
			return;
		}

		foreach (var ni in Resources.FindObjectsOfTypeAll<NetworkIdentity>())
		{
			if (ni != null && ni.PrefabHash != 0) UsedHashes.Add(ni.PrefabHash);
		}
		if (Encyclopedia.WeaponLookup == null) Encyclopedia.WeaponLookup = new Dictionary<string, WeaponMount>();
		if (Encyclopedia.Lookup == null) Encyclopedia.Lookup = new Dictionary<string, UnitDefinition>();
		if (enc.IndexLookup == null) enc.IndexLookup = new List<INetworkDefinition>();

		var donorARH = FindMountBySeeker<ARHSeeker>(enc);
		var donorIR = FindMountBySeeker<IRSeeker>(enc);
		var donorSARH = FindMountBySeeker<SARHSeeker>(enc) ?? donorARH;
		var donorARM = FindMountBySeeker<ARMSeeker>(enc) ?? donorARH;
		var donorCruise = FindMountBySeeker<OpticalSeekerCruiseMissile>(enc) ?? donorARM;
		var donorHypersonic = donorCruise;
		var donorGlide = FindMountBySeeker<OpticalSeekerBomb>(enc) ?? FindBombMount(enc, true);
		var donorTank = FindTankMount(enc);

		Transform holder = OrdnancePack.EnsureHolder();
		int ok = 0, reused = 0;

		foreach (var spec in Specs)
		{
			try
			{
				// Zero-conflict shared deduplication when Su-34 and MiG-31 are both installed
				if (Encyclopedia.WeaponLookup.TryGetValue(spec.mountKey, out var existing) && existing != null)
				{
					Mounts[spec.mountKey] = existing;
					reused++;
					ok++;
					continue;
				}
				if (!_pack.HasPrefab(spec.weaponPrefabName))
				{
					Builder.R($"!! MiG31.Ordnance missing prefab: {spec.weaponPrefabName}");
					continue;
				}
				WeaponMount donor = spec.arch switch
				{
					Archetype.A2A_ARH => donorARH,
					Archetype.A2A_IR => donorIR,
					Archetype.A2A_SARH => donorSARH,
					Archetype.SEAD_ARM => donorARM,
					Archetype.AShM => donorCruise,
					Archetype.Hypersonic => donorHypersonic,
					Archetype.GlideBomb => donorGlide,
					Archetype.DropTank => donorTank,
					_ => donorARH
				};
				if (donor == null)
				{
					Builder.R($"!! MiG31.Ordnance no donor for {spec.mountKey} ({spec.arch})");
					continue;
				}

				WeaponMount created = spec.arch == Archetype.DropTank
					? BuildTankMount(enc, holder, donor, spec)
					: BuildMissileOrBombMount(enc, holder, donor, spec);
				if (created != null)
				{
					Mounts[spec.mountKey] = created;
					ok++;
				}
			}
			catch (Exception ex)
			{
				Builder.R($"!! MiG31.Ordnance {spec.mountKey} failed: {ex.Message}");
				MiG31Plugin.Log.LogWarning($"MiG31.Ordnance {spec.mountKey} failed: {ex}");
			}
		}

		Builder.R($"MiG31.Ordnance: registered {ok}/{Specs.Length} ({reused} reused shared) | {_pack.PrefabCount} prefabs | {_pack.MaterialCount} PBR mats | {_pack.IconCount} HUD icons");
	}

	private static WeaponMount BuildMissileOrBombMount(Encyclopedia enc, Transform holder, WeaponMount donor, WeaponSpec spec)
	{
		var donorInfo = donor.info;
		var donorMissileGo = donorInfo?.weaponPrefab;
		var donorMissile = donorMissileGo != null ? donorMissileGo.GetComponent<Missile>() : null;
		if (donorMissile == null) return null;

		var mGo = Object.Instantiate(donorMissileGo, holder);
		mGo.name = spec.mountKey + "_missile";
		mGo.SetActive(true);
		HideAllRenderers(mGo);

		var vis = _pack.InstantiateVisual(spec.weaponPrefabName, mGo.transform, true);
		if (vis != null)
		{
			vis.transform.localPosition = Vector3.zero;
			vis.transform.localRotation = Quaternion.identity;
			vis.transform.localScale = Vector3.one;
		}

		var missile = mGo.GetComponent<Missile>();
		var ni = mGo.GetComponent<NetworkIdentity>();
		if (ni != null) ni.PrefabHash = MakeStableHash("ru_ord:" + spec.mountKey);

		Vector3 exhaust = _pack.FindSocket(spec.weaponPrefabName, "FX_Exhaust_Main", new Vector3(0f, -0.15f, -2.0f));
		var fxTr = Traverse.Create(missile).Field<Transform>("effectsTransform").Value;
		if (fxTr != null)
		{
			fxTr.localPosition = exhaust;
			if (spec.arch == Archetype.Hypersonic)
				AttachRocketExhaustFromDonor(enc, mGo, fxTr, exhaust);
			else if (spec.thrust > 0f)
				EnsureMissileExhaustVfx(enc, mGo, fxTr, exhaust);
		}
		var flightSnd = Traverse.Create(missile).Field<AudioSource>("flightSound").Value;
		if (flightSnd != null) flightSnd.transform.localPosition = _pack.FindSocket(spec.weaponPrefabName, "SFX_Engine", exhaust);

		TuneMissileAndSeeker(missile, spec);
		if (spec.arch == Archetype.Hypersonic)
		{
			var kg = mGo.AddComponent<KinzhalGuidance>();
			kg.exhaustLocalPos = exhaust;
			kg.cruiseSpeed = 1950f;
			kg.diveSpeed = 2200f;
			kg.maxCrest = 8500f;
			kg.minCrest = 1800f;
			kg.dropDuration = 1.0f;
			kg.sprintDuration = 3.0f;
			kg.armDuration = 4.5f;
			kg.sprintAccel = 32f;
			kg.accel = 58f;
			kg.diveAccel = 95f;

			var pf = Traverse.Create(missile).Field("proxyFuse").GetValue();
			if (pf != null)
			{
				SetF(pf, "enabled", false);
				SetF(pf, "range", 0f);
			}
			SetF(missile, "impactFuse", true);
		}

		var donorDef = ((Unit)donorMissile).definition as MissileDefinition;
		var mDef = donorDef != null ? Object.Instantiate(donorDef) : ScriptableObject.CreateInstance<MissileDefinition>();
		mDef.name = spec.mountKey + "_def";
		mDef.jsonKey = spec.mountKey + "_m";
		mDef.unitName = spec.displayName;
		mDef.code = spec.shortName;
		mDef.description = spec.description;
		mDef.unitPrefab = mGo;
		mDef.value = spec.cost;
		mDef.radarSize = spec.arch == Archetype.Hypersonic ? 0.08f : 0.04f;
		mDef.armorTier = 0.5f;
		mDef.mapOrient = true;
		mDef.iconSize = 0.65f;
		mDef.mapIconSize = 0.65f;
		ApplySpectatorCameraSize(mDef, vis, spec.arch == Archetype.Hypersonic);
		((Unit)missile).definition = mDef;
		mDef.CacheMass();

		enc.missiles.Add(mDef);
		Encyclopedia.Lookup[mDef.jsonKey] = mDef;
		((INetworkDefinition)mDef).LookupIndex = enc.IndexLookup.Count;
		enc.IndexLookup.Add(mDef);
		Missiles[spec.mountKey] = mDef;

		var wInfo = Object.Instantiate(donorInfo);
		wInfo.name = spec.mountKey + "_info";
		wInfo.weaponPrefab = mGo;
		wInfo.weaponName = spec.displayName;
		wInfo.shortName = spec.shortName;
		wInfo.description = spec.description;
		wInfo.massPerRound = spec.unitMassKg;
		wInfo.costPerRound = spec.cost;
		wInfo.blastDamage = spec.blastYield;
		wInfo.pierceDamage = spec.pierceDamage;
		wInfo.maxSpeed = spec.maxSpeedMs;
		wInfo.missile = spec.arch != Archetype.GlideBomb;
		wInfo.glideBomb = spec.arch == Archetype.GlideBomb;
		wInfo.bomb = spec.arch == Archetype.GlideBomb;
		wInfo.overHorizon = spec.arch == Archetype.Hypersonic || spec.arch == Archetype.A2A_ARH || spec.arch == Archetype.AShM || spec.arch == Archetype.SEAD_ARM;
		wInfo.weaponIcon = _pack.GetIcon(spec.iconKey) ?? donorInfo.weaponIcon;
		var trReq = wInfo.targetRequirements;
		if (spec.maxRange > 0f) trReq.maxRange = spec.maxRange;
		if (spec.minRange >= 0f) trReq.minRange = spec.minRange;
		if (spec.maxAlt > 0f) trReq.maxAltitude = spec.maxAlt;
		if (spec.maxTargetSpeed > 0f) trReq.maxSpeed = spec.maxTargetSpeed;
		if (spec.arch == Archetype.A2A_ARH || spec.arch == Archetype.A2A_SARH || spec.arch == Archetype.A2A_IR)
			trReq.minAltitude = Mathf.Max(trReq.minAltitude, 15f);
		trReq.lineOfSight = spec.lineOfSight;
		if (spec.arch == Archetype.Hypersonic)
		{
			trReq.minRange = 3000f;
			trReq.maxRange = 220000f;
			trReq.minAltitude = -100f;
			trReq.maxAltitude = 30000f;
			trReq.minOwnerSpeed = 0f;
			trReq.minAlignment = 180f;
			trReq.minIR = 0f;
			trReq.minRadar = 0f;
			trReq.minValue = 0f;
			trReq.lineOfSight = false;
		}
		wInfo.targetRequirements = trReq;

		SetF(missile, "info", wInfo);

		var mountGo = new GameObject(spec.mountKey + "_mount");
		mountGo.transform.SetParent(holder, false);
		mountGo.SetActive(true);

		List<Vector3> sockets = new List<Vector3>();
		if (!string.IsNullOrEmpty(spec.rackPrefabName) && _pack.HasPrefab(spec.rackPrefabName))
		{
			var rVis = _pack.InstantiateVisual(spec.rackPrefabName, mountGo.transform, false);
			if (rVis != null) rVis.transform.localPosition = Vector3.zero;
			sockets = _pack.FindSocketsContaining(spec.rackPrefabName, "Socket_Weapon_");
		}
		if (sockets.Count == 0)
		{
			for (int i = 0; i < spec.count; i++) sockets.Add(new Vector3(0f, spec.directY, 0f));
		}

		var donorMm = donor.prefab != null ? donor.prefab.GetComponentInChildren<MountedMissile>(true) : null;
		int spawnCount = Mathf.Min(spec.count, sockets.Count);
		for (int i = 0; i < spawnCount; i++)
		{
			var slot = new GameObject($"{spec.mountKey}_slot_{i + 1}");
			slot.transform.SetParent(mountGo.transform, false);
			slot.transform.localPosition = sockets[i];
			slot.transform.localRotation = Quaternion.identity;

			var wVis = _pack.InstantiateVisual(spec.weaponPrefabName, slot.transform, false);
			if (wVis != null)
			{
				wVis.transform.localPosition = Vector3.zero;
				wVis.transform.localRotation = Quaternion.identity;
			}

			var mm = slot.AddComponent<MountedMissile>();
			mm.info = wInfo;
			mm.ammo = 1;
			if (donorMm != null)
			{
				SetF(mm, "railLength", Traverse.Create(donorMm).Field("railLength").GetValue());
				SetF(mm, "railSpeed", Traverse.Create(donorMm).Field("railSpeed").GetValue());
				SetF(mm, "railDirection", Traverse.Create(donorMm).Field("railDirection").GetValue());
			}
			if (spec.arch == Archetype.Hypersonic)
			{
				SetF(mm, "railDirection", MountedMissile.RailDirection.Down);
				SetF(mm, "railLength", 0.65f);
				SetF(mm, "railSpeed", 5.5f);
			}
		}

		var mount = Object.Instantiate(donor);
		mount.name = spec.mountKey;
		mount.jsonKey = spec.mountKey;
		mount.mountName = spec.displayName;
		mount.description = spec.description;
		mount.prefab = mountGo;
		mount.info = wInfo;
		mount.ammo = spawnCount;
		mount.emptyMass = spec.rackMassKg;
		mount.mass = spec.rackMassKg + spec.unitMassKg * spawnCount;
		mount.drag = spec.drag;
		mount.emptyDrag = spec.drag * 0.25f;
		mount.emptyCost = spec.cost * 0.05f;
		mount.dontAutomaticallyAddToEncyclopedia = false;

		RegisterWeaponMount(enc, mount);
		return mount;
	}

	private static WeaponMount BuildTankMount(Encyclopedia enc, Transform holder, WeaponMount donor, WeaponSpec spec)
	{
		var mountGo = donor.prefab != null ? Object.Instantiate(donor.prefab, holder) : new GameObject(spec.mountKey + "_mount");
		if (mountGo.transform.parent != holder) mountGo.transform.SetParent(holder, false);
		mountGo.name = spec.mountKey + "_mount";
		mountGo.SetActive(true);
		HideAllRenderers(mountGo);

		_pack.InstantiateVisual(spec.weaponPrefabName, mountGo.transform, false);

		var wInfo = Object.Instantiate(donor.info);
		wInfo.name = spec.mountKey + "_info";
		wInfo.weaponName = spec.displayName;
		wInfo.shortName = spec.shortName;
		wInfo.description = spec.description;
		wInfo.massPerRound = spec.unitMassKg;
		wInfo.costPerRound = spec.cost;
		wInfo.weaponIcon = _pack.GetIcon(spec.iconKey) ?? donor.info.weaponIcon;

		var mount = Object.Instantiate(donor);
		mount.name = spec.mountKey;
		mount.jsonKey = spec.mountKey;
		mount.mountName = spec.displayName;
		mount.description = spec.description;
		mount.prefab = mountGo;
		mount.info = wInfo;
		mount.emptyMass = spec.unitMassKg;
		mount.mass = spec.unitMassKg;
		mount.drag = spec.drag;
		mount.emptyDrag = spec.drag;
		mount.dontAutomaticallyAddToEncyclopedia = false;

		RegisterWeaponMount(enc, mount);
		return mount;
	}

	private static void TuneMissileAndSeeker(Missile missile, WeaponSpec spec)
	{
		float donorMass = Mathf.Max(10f, Traverse.Create(missile).Field<float>("mass").Value);
		float donorFinArea = Traverse.Create(missile).Field<float>("finArea").Value;
		float massRatio = Mathf.Clamp(spec.unitMassKg / donorMass, 0.75f, 14f);
		if (donorFinArea > 0.001f)
			SetF(missile, "finArea", donorFinArea * massRatio * (spec.arch == Archetype.GlideBomb ? 1.45f : 1.10f));

		SetF(missile, "mass", spec.unitMassKg);
		SetF(missile, "blastYield", spec.blastYield);
		SetF(missile, "pierceDamage", spec.pierceDamage);

		// Missile.cs line 1325 uses maxTurnRate in DEGREES/sec!
		float turnDeg = spec.arch switch
		{
			Archetype.A2A_IR => (spec.mountKey.Contains("r73") || spec.mountKey.Contains("r60")) ? 120f : 105f,
			Archetype.A2A_ARH => spec.mountKey.Contains("r77") ? 90f : 80f,
			Archetype.A2A_SARH => 80f,
			Archetype.SEAD_ARM => 55f,
			Archetype.AShM => 42f,
			Archetype.GlideBomb => 38f,
			Archetype.Hypersonic => 48f,
			_ => 60f
		};
		float torqueVal = spec.arch switch
		{
			Archetype.A2A_IR => 32f,
			Archetype.A2A_ARH => 28f,
			Archetype.A2A_SARH => 28f,
			Archetype.SEAD_ARM => 22f,
			Archetype.Hypersonic => 28f,
			_ => 18f
		};
		float gLim = spec.arch == Archetype.GlideBomb ? Mathf.Max(spec.gLimit, 10f) : Mathf.Max(spec.gLimit, 8f);
		SetF(missile, "gLimit", gLim);
		SetF(missile, "maxTurnRate", turnDeg);
		SetF(missile, "torque", torqueVal);
		if (spec.ssDrag > 0f) SetF(missile, "supersonicDrag", spec.ssDrag);

		var motorsObj = Traverse.Create(missile).Field("motors").GetValue() as Array;
		if (motorsObj != null && motorsObj.Length > 0 && spec.thrust > 0f)
		{
			var mot = motorsObj.GetValue(0);
			if (mot != null)
			{
				SetF(mot, "thrust", spec.thrust);
				SetF(mot, "burnTime", spec.burnTime);
				SetF(mot, "fuelMass", spec.fuelMass > 0f ? spec.fuelMass : spec.unitMassKg * 0.35f);
				SetF(mot, "topSpeed", spec.maxSpeedMs);
				SetF(mot, "IR_intensity", Mathf.Clamp(spec.thrust / 14000f, 0.9f, 6.0f));
			}
		}

		// Seeker-specific realistic tuning
		var arh = missile.GetComponentInChildren<ARHSeeker>(true);
		if (arh != null)
		{
			SetF(arh, "loftAmount", spec.loftAmount);
			SetF(arh, "terminalRange", spec.maxRange > 80000f ? 18000f : 12000f);
			SetF(arh, "selfDestructAtSpeed", 190f);
			SetF(arh, "maxLead", 5.5f);
			SetF(arh, "homeOnJam", true);
			SetF(arh, "jamTolerance", 0.55f);
		}
		var sarh = missile.GetComponentInChildren<SARHSeeker>(true);
		if (sarh != null)
		{
			SetF(sarh, "loftAmount", spec.loftAmount);
			SetF(sarh, "selfDestructAtSpeed", 190f);
			SetF(sarh, "maxLead", 5.0f);
		}
		var ir = missile.GetComponentInChildren<IRSeeker>(true);
		if (ir != null)
		{
			SetF(ir, "flareRejectionBase", spec.mountKey.Contains("r73") ? 0.55f : 0.35f);
			SetF(ir, "selfDestructAtSpeed", 150f);
			SetF(ir, "maxLead", 4.5f);
		}
		var arm = missile.GetComponentInChildren<ARMSeeker>(true);
		if (arm != null)
		{
			SetF(arm, "loftAmount", spec.loftAmount);
			SetF(arm, "selfDestructAtSpeed", 180f);
			SetF(arm, "maxTargetSpeed", spec.maxTargetSpeed > 0f ? spec.maxTargetSpeed : 100f);
		}
		var cruise = missile.GetComponentInChildren<OpticalSeekerCruiseMissile>(true);
		if (cruise != null)
		{
			bool isHyper = spec.arch == Archetype.Hypersonic;
			SetF(cruise, "altitudeTarget", spec.cruiseAlt > 0f ? spec.cruiseAlt : 20f);
			SetF(cruise, "terminalRange", isHyper ? 14000f : 2500f);
			SetF(cruise, "maxTargetSpeed", spec.maxTargetSpeed > 0f ? spec.maxTargetSpeed : 40f);
			if (isHyper)
			{
				var topAtk = Traverse.Create(cruise).Field("topAttack").GetValue();
				if (topAtk != null) SetF(topAtk, "Amount", 0f);
			}
		}
		var bomb = missile.GetComponentInChildren<OpticalSeekerBomb>(true);
		if (bomb != null)
		{
			SetF(bomb, "searchRadius", 160f);
			SetF(bomb, "maxTargetSpeed", spec.maxTargetSpeed > 0f ? spec.maxTargetSpeed : 35f);
		}
	}

	public static WeaponMount Get(string key) => Mounts.TryGetValue(key, out var m) ? m : null;

	public static List<WeaponMount> GetMany(params string[] keys)
	{
		var list = new List<WeaponMount>();
		foreach (var k in keys)
		{
			if (Mounts.TryGetValue(k, out var m) && m != null) list.Add(m);
		}
		return list;
	}

	private static void RegisterWeaponMount(Encyclopedia enc, WeaponMount mount)
	{
		enc.weaponMounts.Add(mount);
		Encyclopedia.WeaponLookup[mount.jsonKey] = mount;
		((INetworkDefinition)mount).LookupIndex = enc.IndexLookup.Count;
		enc.IndexLookup.Add(mount);
	}

	private static void HideAllRenderers(GameObject go)
	{
		foreach (var r in go.GetComponentsInChildren<Renderer>(true))
		{
			if (r != null && (r is MeshRenderer || r is SkinnedMeshRenderer))
				r.enabled = false;
		}
	}

	private static void ApplySpectatorCameraSize(MissileDefinition mDef, GameObject vis, bool isHeavy)
	{
		float zSpan = 4.0f, ySpan = 1.0f;
		if (vis != null)
		{
			var rends = vis.GetComponentsInChildren<MeshRenderer>(true);
			if (rends.Length > 0)
			{
				var b = rends[0].bounds;
				for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
				zSpan = Mathf.Max(zSpan, b.size.z);
				ySpan = Mathf.Max(ySpan, Mathf.Max(b.size.x, b.size.y));
			}
		}
		mDef.length = isHeavy ? Mathf.Max(11.0f, zSpan * 1.6f) : Mathf.Max(5.5f, zSpan * 1.45f);
		mDef.width = isHeavy ? Mathf.Max(4.2f, ySpan * 2.5f) : Mathf.Max(2.8f, ySpan * 2.5f);
		mDef.height = isHeavy ? Mathf.Max(4.2f, ySpan * 2.5f) : Mathf.Max(2.8f, ySpan * 2.5f);
	}

	private static void AttachRocketExhaustFromDonor(Encyclopedia enc, GameObject mGo, Transform fxTr, Vector3 exhaustPos)
	{
		fxTr.localPosition = exhaustPos;
		fxTr.localRotation = Quaternion.identity;

		var ballisticDonor = FindMountBySeeker<BallisticMissileGuidance>(enc);
		var vfxDonor = ballisticDonor ?? FindMountBySeeker<ARHSeeker>(enc);
		float vfxScale = ballisticDonor != null ? 0.75f : 1.45f;
		var donorGo = vfxDonor?.info?.weaponPrefab;
		var donorMissile = donorGo != null ? donorGo.GetComponent<Missile>() : null;
		if (donorMissile == null)
		{
			EnsureMissileExhaustVfx(enc, mGo, fxTr, exhaustPos);
			return;
		}

		// Clear weak turbojet cruise-missile exhaust FX (keep explosion/impact effects intact)
		foreach (var ps in mGo.GetComponentsInChildren<ParticleSystem>(true))
		{
			if (ps == null) continue;
			string pn = ps.name.ToLowerInvariant();
			if (pn.Contains("explo") || pn.Contains("destr") || pn.Contains("splash") || pn.Contains("hit") || pn.Contains("impact")) continue;
			ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ps.gameObject.SetActive(false);
		}
		foreach (var te in mGo.GetComponentsInChildren<TrailEmitter>(true))
		{
			if (te == null) continue;
			te.gameObject.SetActive(false);
		}
		foreach (var lt in mGo.GetComponentsInChildren<Light>(true))
		{
			if (lt == null) continue;
			lt.enabled = false;
		}

		var donorMotors = Traverse.Create(donorMissile).Field("motors").GetValue() as Array;
		var donorMot = (donorMotors != null && donorMotors.Length > 0) ? donorMotors.GetValue(0) : null;
		if (donorMot == null)
		{
			EnsureMissileExhaustVfx(enc, mGo, fxTr, exhaustPos);
			return;
		}

		var psList = new List<ParticleSystem>();
		var srcPs = Traverse.Create(donorMot).Field("particleSystems").GetValue() as ParticleSystem[];
		if (srcPs != null)
		{
			foreach (var p in srcPs)
			{
				if (p == null) continue;
				var clone = Object.Instantiate(p.gameObject, fxTr, false);
				clone.SetActive(true);
				clone.transform.localPosition = Vector3.zero;
				clone.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
				clone.transform.localScale = Vector3.one * vfxScale;
				var cps = clone.GetComponent<ParticleSystem>();
				if (cps != null)
				{
					var main = cps.main;
					main.playOnAwake = false;
					cps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
					psList.Add(cps);
				}
			}
		}

		var teList = new List<TrailEmitter>();
		var srcTe = Traverse.Create(donorMot).Field("trailEmitters").GetValue() as TrailEmitter[];
		if (srcTe != null)
		{
			foreach (var t in srcTe)
			{
				if (t == null) continue;
				var clone = Object.Instantiate(t.gameObject, fxTr, false);
				clone.SetActive(true);
				clone.transform.localPosition = Vector3.zero;
				clone.transform.localRotation = Quaternion.identity;
				clone.transform.localScale = Vector3.one * vfxScale;
				var cte = clone.GetComponent<TrailEmitter>();
				if (cte != null) teList.Add(cte);
			}
		}

		var ltList = new List<Light>();
		var srcLt = Traverse.Create(donorMot).Field("lights").GetValue() as Light[];
		if (srcLt != null)
		{
			foreach (var l in srcLt)
			{
				if (l == null) continue;
				var clone = Object.Instantiate(l.gameObject, fxTr, false);
				clone.SetActive(true);
				clone.transform.localPosition = Vector3.zero;
				var clt = clone.GetComponent<Light>();
				if (clt != null)
				{
					clt.enabled = false;
					ltList.Add(clt);
				}
			}
		}

		var auList = new List<AudioSource>();
		var srcAu = Traverse.Create(donorMot).Field("audioSources").GetValue() as AudioSource[];
		if (srcAu != null)
		{
			foreach (var a in srcAu)
			{
				if (a == null) continue;
				var clone = Object.Instantiate(a.gameObject, fxTr, false);
				clone.SetActive(true);
				clone.transform.localPosition = Vector3.zero;
				var cau = clone.GetComponent<AudioSource>();
				if (cau != null)
				{
					cau.playOnAwake = false;
					cau.Stop();
					auList.Add(cau);
				}
			}
		}

		var missile = mGo.GetComponent<Missile>();
		if (missile != null)
		{
			var motorsObj = Traverse.Create(missile).Field("motors").GetValue() as Array;
			if (motorsObj != null && motorsObj.Length > 0)
			{
				var mot = motorsObj.GetValue(0);
				if (mot != null)
				{
					SetF(mot, "particleSystems", psList.ToArray());
					SetF(mot, "trailEmitters", teList.ToArray());
					SetF(mot, "lights", ltList.ToArray());
					SetF(mot, "audioSources", auList.ToArray());
					SetF(mot, "delayTimer", 1.0f);
					SetF(mot, "activated", false);
				}
			}
		}
	}

	private static void EnsureMissileExhaustVfx(Encyclopedia enc, GameObject mGo, Transform fxTr, Vector3 exhaustPos)
	{
		fxTr.localPosition = exhaustPos;
		fxTr.localRotation = Quaternion.identity;

		var psList = new List<ParticleSystem>();
		foreach (var ps in mGo.GetComponentsInChildren<ParticleSystem>(true))
		{
			if (ps == null) continue;
			string pn = ps.name.ToLowerInvariant();
			if (pn.Contains("explo") || pn.Contains("destr") || pn.Contains("splash") || pn.Contains("hit") || pn.Contains("impact")) continue;
			ps.gameObject.SetActive(true);
			ps.transform.SetParent(fxTr, false);
			ps.transform.localPosition = Vector3.zero;
			ps.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
			psList.Add(ps);
		}
		// Guarantee a crisp rocket flame plume on every powered missile
		psList.AddRange(MissileExhaustFx.CreateFlamePlume(fxTr, 1.05f));
		var teList = new List<TrailEmitter>();
		foreach (var te in mGo.GetComponentsInChildren<TrailEmitter>(true))
		{
			if (te == null) continue;
			te.transform.SetParent(fxTr, false);
			te.transform.localPosition = Vector3.zero;
			te.transform.localRotation = Quaternion.identity;
			teList.Add(te);
		}

		var missile = mGo.GetComponent<Missile>();
		if (missile != null)
		{
			var motorsObj = Traverse.Create(missile).Field("motors").GetValue() as Array;
			if (motorsObj != null && motorsObj.Length > 0)
			{
				var mot = motorsObj.GetValue(0);
				if (mot != null)
				{
					if (psList.Count > 0) SetF(mot, "particleSystems", psList.ToArray());
					if (teList.Count > 0) SetF(mot, "trailEmitters", teList.ToArray());
				}
			}
		}
	}

	private static void SetF(object o, string field, object val)
	{
		if (o == null) return;
		var tr = Traverse.Create(o).Field(field);
		if (tr.FieldExists()) tr.SetValue(val);
	}

	private static int MakeStableHash(string key)
	{
		unchecked
		{
			uint h = 2166136261u;
			for (int i = 0; i < key.Length; i++)
			{
				h ^= key[i];
				h *= 16777619u;
			}
			int res = (int)h;
			if (res == 0) res = 0x31310001;
			while (!UsedHashes.Add(res)) res++;
			return res;
		}
	}

	private static WeaponMount FindMountBySeeker<T>(Encyclopedia enc) where T : MissileSeeker
	{
		return enc.weaponMounts.FirstOrDefault(m =>
			m != null && m.info != null && m.info.weaponPrefab != null &&
			m.info.weaponPrefab.GetComponentInChildren<T>(true) != null &&
			(m.jsonKey == null || !m.jsonKey.StartsWith("ru_ord_", StringComparison.OrdinalIgnoreCase)));
	}

	private static WeaponMount FindBombMount(Encyclopedia enc, bool glide)
	{
		return enc.weaponMounts.FirstOrDefault(m =>
			m != null && m.info != null && m.info.weaponPrefab != null &&
			(m.jsonKey == null || !m.jsonKey.StartsWith("ru_ord_", StringComparison.OrdinalIgnoreCase)) &&
			(glide ? m.info.glideBomb : (m.info.bomb && !m.info.glideBomb)));
	}

	private static WeaponMount FindTankMount(Encyclopedia enc)
	{
		return enc.weaponMounts.FirstOrDefault(m =>
			m != null && m.prefab != null && m.prefab.GetComponentInChildren<FuelTank>(true) != null &&
			(m.jsonKey == null || !m.jsonKey.StartsWith("ru_ord_", StringComparison.OrdinalIgnoreCase)))
			?? enc.weaponMounts.FirstOrDefault(m => m != null && m.jsonKey != null && m.jsonKey.IndexOf("tank", StringComparison.OrdinalIgnoreCase) >= 0);
	}
}
