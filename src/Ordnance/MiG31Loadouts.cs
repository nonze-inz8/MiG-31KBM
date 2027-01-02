using System.Collections.Generic;
using NuclearOption.SavedMission;

namespace MiG31.Ordnance;

internal static class MiG31Loadouts
{
	private static readonly string[] CenterlineKeys = new string[]
	{
		"ru_ord_kh47m2_kinzhal"
	};

	private static readonly string[] BellyKeys = new string[]
	{
		"ru_ord_r37m",
		"ru_ord_r33s",
		"ru_ord_r77_1",
		"ru_ord_kh58ushk"
	};

	private static readonly string[] InnerWingKeys = new string[]
	{
		"ru_ord_r77_1_3x",
		"ru_ord_r77_1_2x",
		"ru_ord_r77_1",
		"ru_ord_r73_2x",
		"ru_ord_r73",
		"ru_ord_r40rd",
		"ru_ord_r40td",
		"ru_ord_r60m_2x",
		"ru_ord_kh31p",
		"ru_ord_kh31a",
		"ru_ord_kab1500kr",
		"ru_ord_ptb2500"
	};

	private static readonly string[] OuterWingKeys = new string[]
	{
		"ru_ord_r77_1_2x",
		"ru_ord_r77_1",
		"ru_ord_r73_2x",
		"ru_ord_r73",
		"ru_ord_r60m_2x",
		"ru_ord_r40rd",
		"ru_ord_r40td",
		"ru_ord_kh31p",
		"ru_ord_kh31a",
		"ru_ord_ptb2500"
	};

	public static void ApplyWeaponOptions(WeaponManager wm)
	{
		if (wm == null || wm.hardpointSets == null) return;
		int updated = 0;
		for (int i = 0; i < wm.hardpointSets.Length; i++)
		{
			var set = wm.hardpointSets[i];
			if (set == null || set.name == "Internal Cannon" || set.name == "Tail Hook") continue;

			string[] keys = set.name switch
			{
				"Forward Weapon Bay" => CenterlineKeys,
				"Side Weapon Bays" => BellyKeys,
				"Rear Belly Stations" => BellyKeys,
				"Outer Wing Pylons" => OuterWingKeys,
				_ => InnerWingKeys
			};

			var opts = MiG31OrdnanceRegistry.GetMany(keys);
			if (opts.Count > 0)
			{
				set.weaponOptions = opts;
				updated++;
			}
		}
		Builder.R($"MiG31Loadouts: assigned custom Russian ordnance on {updated} hardpoint sets");
	}

	public static void ApplyPresets(AircraftParameters par, WeaponManager wm)
	{
		if (par == null || wm == null || wm.hardpointSets == null) return;
		int n = wm.hardpointSets.Length;
		int idxGun = FindSet(wm, "Internal Cannon");
		int idxFwd = FindSet(wm, "Forward Weapon Bay");    // C1 Kinzhal
		int idxSide = FindSet(wm, "Side Weapon Bays");     // L1/R1 belly
		int idxRear = FindSet(wm, "Rear Belly Stations");  // L2/R2 belly
		int idxOut = FindSet(wm, "Outer Wing Pylons");     // L4/R4 wing
		int idxIn = FindSet(wm, "Inner Wing Pylons");      // L3/R3 wing
		if (idxIn < 0)
		{
			for (int i = 0; i < n; i++)
			{
				var s = wm.hardpointSets[i];
				if (s != null && s.name != "Internal Cannon" && i != idxFwd && i != idxSide && i != idxRear && i != idxOut)
				{
					idxIn = i;
					break;
				}
			}
		}

		Loadout Make(Dictionary<int, string> map)
		{
			var list = new List<Loadout.Mount>(n);
			for (int i = 0; i < n; i++) list.Add(new Loadout.Mount());
			// Preserve internal cannon from existing default loadout (or hardpointSet options)
			WeaponMount gunMount = null;
			if (idxGun >= 0 && idxGun < n)
			{
				if (par.DefaultPlayerLoadout != null)
				{
					var dm = par.DefaultPlayerLoadout.mounts;
					if (dm != null && idxGun < dm.Count && dm[idxGun].WeaponMount != null)
						gunMount = dm[idxGun].WeaponMount;
				}
				if (gunMount == null && wm.hardpointSets[idxGun].weaponOptions?.Count > 0)
					gunMount = wm.hardpointSets[idxGun].weaponOptions[0];
				if (gunMount != null)
					list[idxGun] = new Loadout.Mount(gunMount);
			}

			foreach (var kv in map)
			{
				if (kv.Key >= 0 && kv.Key < n && !string.IsNullOrEmpty(kv.Value))
				{
					var m = MiG31OrdnanceRegistry.Get(kv.Value);
					if (m != null)
						list[kv.Key] = new Loadout.Mount(m);
				}
			}
			// Enforce belly mutual exclusion: Kinzhal C1 <-> AKU-410 belly
			if (idxFwd >= 0 && idxFwd < n && list[idxFwd].WeaponMount != null)
			{
				if (idxSide >= 0 && idxSide < n) list[idxSide] = new Loadout.Mount();
				if (idxRear >= 0 && idxRear < n) list[idxRear] = new Loadout.Mount();
			}
			var lo = new Loadout(list);
			lo.DebugCopyRuntimeToInspector();
			return lo;
		}

		var presets = new StandardLoadout[]
		{
			new StandardLoadout
			{
				Name = "Kinzhal Hypersonic Raid",
				FuelRatio = 1.0f,
				loadout = Make(new Dictionary<int, string> {
					[idxFwd] = "ru_ord_kh47m2_kinzhal",
					[idxIn] = "ru_ord_ptb2500",
					[idxOut] = "ru_ord_r77_1"
				})
			},
			new StandardLoadout
			{
				Name = "Interceptor (R-37M Full)",
				FuelRatio = 1.0f,
				loadout = Make(new Dictionary<int, string> {
					[idxSide] = "ru_ord_r37m",
					[idxRear] = "ru_ord_r37m",
					[idxIn] = "ru_ord_r77_1_2x",
					[idxOut] = "ru_ord_r73_2x"
				})
			},
			new StandardLoadout
			{
				Name = "Interceptor (Classic R-33S)",
				FuelRatio = 1.0f,
				loadout = Make(new Dictionary<int, string> {
					[idxSide] = "ru_ord_r33s",
					[idxRear] = "ru_ord_r33s",
					[idxIn] = "ru_ord_r40rd",
					[idxOut] = "ru_ord_r60m_2x"
				})
			},
			new StandardLoadout
			{
				Name = "SEAD / Anti-Ship",
				FuelRatio = 1.0f,
				loadout = Make(new Dictionary<int, string> {
					[idxSide] = "ru_ord_kh58ushk",
					[idxRear] = "ru_ord_r37m",
					[idxIn] = "ru_ord_kh31p",
					[idxOut] = "ru_ord_r73"
				})
			},
		};

		par.StandardLoadouts = presets;
		par.DefaultPlayerLoadout = presets[0].loadout;
		Builder.R($"MiG31Loadouts: applied {presets.Length} custom Russian presets");
	}

	private static int FindSet(WeaponManager wm, string name)
	{
		for (int i = 0; i < wm.hardpointSets.Length; i++)
		{
			if (wm.hardpointSets[i] != null && wm.hardpointSets[i].name == name) return i;
		}
		return -1;
	}
}
