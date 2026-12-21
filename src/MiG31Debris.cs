using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace MiG31;

public class MiG31Debris : MonoBehaviour
{
	private class Piece
	{
		public readonly List<Material> mats = new List<Material>();

		public readonly List<List<int>> tris = new List<List<int>>();

		public readonly List<Vector3> v = new List<Vector3>();

		public readonly List<Vector3> n = new List<Vector3>();

		public readonly List<Vector2> uv = new List<Vector2>();

		public Bounds b;

		public bool any;

		public MaterialPropertyBlock mpb;

		public int Sub(Material m)
		{
			int num = mats.IndexOf(m);
			if (num < 0)
			{
				mats.Add(m);
				tris.Add(new List<int>());
				num = mats.Count - 1;
			}
			return num;
		}
	}

	public Aircraft aircraft;

	public UnitPart[] parts;

	public Transform[] chunks;

	public int[] chunkPart;

	public bool[] core;

	public Vector3[] sizes;

	public bool enabledDebris = true;

	private bool[] done;

	private float next;

	private float deadSince = -1f;

	private const float CELL = 0.8f;

	private const float LIFE = 30f;

	private const int MAX_PIECES = 60;

	private void Update()
	{
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Expected Obj, but got Unknown
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Expected Obj, but got Unknown
		if (!enabledDebris || parts == null || chunks == null || Time.time < next)
		{
			return;
		}
		next = Time.time + 0.1f;
		if (done == null)
		{
			done = new bool[parts.Length];
		}
		if (((Object)aircraft == (Object)null || ((Unit)aircraft).disabled) && deadSince < 0f)
		{
			deadSince = Time.time;
		}
		for (int i = 0; i < parts.Length; i++)
		{
			if (!done[i] && !((Object)parts[i] == (Object)null) && parts[i].IsDetached())
			{
				done[i] = true;
				try
				{
					Burst(i);
				}
				catch (Exception ex)
				{
					MiG31Plugin.Log.LogWarning((object)("MiG-31 debris: " + ex.Message));
				}
			}
		}
	}

	private void Burst(int p)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected Obj, but got Unknown
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Expected Obj, but got Unknown
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_080f: Unknown result type (might be due to invalid IL or missing references)
		//IL_081a: Expected Obj, but got Unknown
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Expected Obj, but got Unknown
		//IL_082e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0839: Expected Obj, but got Unknown
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Expected Obj, but got Unknown
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Expected Obj, but got Unknown
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Expected Obj, but got Unknown
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_07db: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ea: Expected Obj, but got Unknown
		//IL_0441: Unknown result type (might be due to invalid IL or missing references)
		//IL_0446: Unknown result type (might be due to invalid IL or missing references)
		//IL_0448: Unknown result type (might be due to invalid IL or missing references)
		//IL_044d: Unknown result type (might be due to invalid IL or missing references)
		//IL_045a: Expected Obj, but got Unknown
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Expected Obj, but got Unknown
		//IL_049a: Unknown result type (might be due to invalid IL or missing references)
		//IL_049f: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0200: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Unknown result type (might be due to invalid IL or missing references)
		//IL_020a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_021c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_022e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		//IL_0238: Unknown result type (might be due to invalid IL or missing references)
		//IL_023a: Unknown result type (might be due to invalid IL or missing references)
		//IL_023c: Unknown result type (might be due to invalid IL or missing references)
		//IL_023e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0254: Unknown result type (might be due to invalid IL or missing references)
		//IL_0258: Unknown result type (might be due to invalid IL or missing references)
		//IL_026a: Unknown result type (might be due to invalid IL or missing references)
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		//IL_028e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0295: Unknown result type (might be due to invalid IL or missing references)
		//IL_051e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0523: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0598: Unknown result type (might be due to invalid IL or missing references)
		//IL_059d: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_05bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_061d: Unknown result type (might be due to invalid IL or missing references)
		//IL_062a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0631: Unknown result type (might be due to invalid IL or missing references)
		//IL_0636: Unknown result type (might be due to invalid IL or missing references)
		//IL_063b: Unknown result type (might be due to invalid IL or missing references)
		//IL_063e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0645: Unknown result type (might be due to invalid IL or missing references)
		//IL_064d: Unknown result type (might be due to invalid IL or missing references)
		//IL_068e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0693: Unknown result type (might be due to invalid IL or missing references)
		//IL_0695: Unknown result type (might be due to invalid IL or missing references)
		//IL_0697: Unknown result type (might be due to invalid IL or missing references)
		//IL_0698: Unknown result type (might be due to invalid IL or missing references)
		//IL_069d: Unknown result type (might be due to invalid IL or missing references)
		//IL_06a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_06a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_06aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b5: Expected Obj, but got Unknown
		//IL_06bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_06c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_06c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_06fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0706: Unknown result type (might be due to invalid IL or missing references)
		//IL_070b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0727: Unknown result type (might be due to invalid IL or missing references)
		//IL_0731: Unknown result type (might be due to invalid IL or missing references)
		//IL_073b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0748: Unknown result type (might be due to invalid IL or missing references)
		//IL_0752: Unknown result type (might be due to invalid IL or missing references)
		//IL_0757: Unknown result type (might be due to invalid IL or missing references)
		//IL_0761: Unknown result type (might be due to invalid IL or missing references)
		//IL_0766: Unknown result type (might be due to invalid IL or missing references)
		//IL_0791: Expected Obj, but got Unknown
		//IL_0793: Unknown result type (might be due to invalid IL or missing references)
		//IL_07a5: Expected Obj, but got Unknown
		//IL_02f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_031d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_033e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0343: Unknown result type (might be due to invalid IL or missing references)
		//IL_0348: Unknown result type (might be due to invalid IL or missing references)
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0351: Unknown result type (might be due to invalid IL or missing references)
		//IL_032f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0334: Unknown result type (might be due to invalid IL or missing references)
		//IL_0353: Unknown result type (might be due to invalid IL or missing references)
		//IL_0370: Unknown result type (might be due to invalid IL or missing references)
		//IL_0365: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0385: Unknown result type (might be due to invalid IL or missing references)
		//IL_0387: Unknown result type (might be due to invalid IL or missing references)
		//IL_038c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0391: Unknown result type (might be due to invalid IL or missing references)
		UnitPart val = parts[p];
		Rigidbody val2;
		if ((Object)val.rb != (Object)null)
		{
			val2 = val.rb;
		}
		else
		{
			val2 = (((Object)aircraft != (Object)null) ? ((Unit)aircraft).rb : null);
		}
		Vector3 position = ((Component)val).transform.position;
		Transform val3 = null;
		try
		{
			val3 = Datum.origin;
		}
		catch
		{
		}
		Random rnd = new Random(((Object)val).GetInstanceID() ^ (int)(Time.time * 1000f));
		HashSet<Renderer> gone = new HashSet<Renderer>();
		int num = 0;
		for (int i = 0; i < chunks.Length; i++)
		{
			if (chunkPart[i] != p || core[i] || (Object)chunks[i] == (Object)null)
			{
				continue;
			}
			Transform val4 = chunks[i];
			Dictionary<Vector3Int, Piece> dictionary = new Dictionary<Vector3Int, Piece>();
			Matrix4x4 worldToLocalMatrix = val4.worldToLocalMatrix;
			MeshFilter[] componentsInChildren = ((Component)val4).GetComponentsInChildren<MeshFilter>(true);
			Vector3 val13;
			foreach (MeshFilter val5 in componentsInChildren)
			{
				MeshRenderer component = ((Component)val5).GetComponent<MeshRenderer>();
				Mesh sharedMesh = val5.sharedMesh;
				if ((Object)component == (Object)null || (Object)sharedMesh == (Object)null || !sharedMesh.isReadable)
				{
					continue;
				}
				gone.Add((Renderer)component);
				Matrix4x4 val6 = worldToLocalMatrix * ((Component)val5).transform.localToWorldMatrix;
				Vector3[] vertices = sharedMesh.vertices;
				Vector3[] normals = sharedMesh.normals;
				Vector2[] uv = sharedMesh.uv;
				bool flag = normals != null && normals.Length == vertices.Length;
				bool flag2 = uv != null && uv.Length == vertices.Length;
				MaterialPropertyBlock val7 = new MaterialPropertyBlock();
				((Renderer)component).GetPropertyBlock(val7);
				Material[] sharedMaterials = ((Renderer)component).sharedMaterials;
				for (int k = 0; k < sharedMesh.subMeshCount; k++)
				{
					int[] triangles = sharedMesh.GetTriangles(k);
					Material m = sharedMaterials[Mathf.Min(k, sharedMaterials.Length - 1)];
					for (int l = 0; l + 2 < triangles.Length; l += 3)
					{
						Vector3 val8 = val6.MultiplyPoint3x4(vertices[triangles[l]]);
						Vector3 val9 = val6.MultiplyPoint3x4(vertices[triangles[l + 1]]);
						Vector3 val10 = val6.MultiplyPoint3x4(vertices[triangles[l + 2]]);
						Vector3 val11 = (val8 + val9 + val10) / 3f;
						Vector3Int key = new Vector3Int(Mathf.FloorToInt(val11.x / 0.8f), Mathf.FloorToInt(val11.y / 0.8f), Mathf.FloorToInt(val11.z / 0.8f));
						if (!dictionary.TryGetValue(key, out var value))
						{
							Piece piece = new Piece
							{
								mpb = val7
							};
							Piece piece2 = piece;
							dictionary[key] = piece;
							value = piece2;
						}
						int index = value.Sub(m);
						for (int n = 0; n < 3; n++)
						{
							int num2 = triangles[l + n];
							Vector3 val12 = n switch
							{
								1 => val9, 
								0 => val8, 
								_ => val10, 
							};
							value.tris[index].Add(value.v.Count);
							value.v.Add(val12);
							List<Vector3> n2 = value.n;
							Vector3 item;
							if (!flag)
							{
								item = Vector3.up;
							}
							else
							{
								val13 = val6.MultiplyVector(normals[num2]);
								item = val13.normalized;
							}
							n2.Add(item);
							value.uv.Add(flag2 ? uv[num2] : Vector2.zero);
							if (!value.any)
							{
								value.b = new Bounds(val12, Vector3.zero);
								value.any = true;
							}
							else
							{
								value.b.Encapsulate(val12);
							}
						}
					}
				}
			}
			foreach (Piece value2 in dictionary.Values)
			{
				if (value2.any && value2.v.Count >= 3 && num < 400)
				{
					Vector3 center = value2.b.center;
					Mesh val14 = new Mesh
					{
						name = "mig31_debris"
					};
					if (value2.v.Count > 65000)
					{
						val14.indexFormat = (IndexFormat)1;
					}
					Vector3[] array = new Vector3[value2.v.Count];
					for (int num3 = 0; num3 < array.Length; num3++)
					{
						array[num3] = value2.v[num3] - center;
					}
					val14.vertices = array;
					val14.normals = value2.n.ToArray();
					val14.uv = value2.uv.ToArray();
					val14.uv2 = val14.uv;
					Color32[] array2 = new Color32[array.Length];
					for (int num4 = 0; num4 < array2.Length; num4++)
					{
						array2[num4] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
					}
					val14.colors32 = array2;
					val14.subMeshCount = value2.mats.Count;
					for (int num5 = 0; num5 < value2.mats.Count; num5++)
					{
						val14.SetTriangles(value2.tris[num5], num5, false);
					}
					val14.RecalculateBounds();
					val14.RecalculateTangents();
					GameObject val15 = new GameObject("MiG31_debris")
					{
						layer = ((Component)val).gameObject.layer
					};
					Transform transform = val15.transform;
					transform.position = val4.TransformPoint(center);
					transform.rotation = val4.rotation;
					transform.localScale = val4.lossyScale;
					transform.SetParent(val3, true);
					val15.AddComponent<MeshFilter>().sharedMesh = val14;
					MeshRenderer val16 = val15.AddComponent<MeshRenderer>();
					((Renderer)val16).sharedMaterials = value2.mats.ToArray();
					((Renderer)val16).SetPropertyBlock(value2.mpb);
					Rigidbody val17 = val15.AddComponent<Rigidbody>();
					Vector3 val18 = Vector3.Scale(value2.b.size, transform.lossyScale);
					val17.mass = Mathf.Clamp(val18.x * val18.y * val18.z * 90f, 6f, 120f);
					val17.drag = 0.08f;
					val17.angularDrag = 0.05f;
					val17.interpolation = (RigidbodyInterpolation)1;
					Vector3 position2 = transform.position;
					val13 = position2 - position;
					Vector3 normalized = val13.normalized;
					val17.linearVelocity = (((Object)val2 != (Object)null) ? val2.GetPointVelocity(position2) : Vector3.zero) + normalized * (3f + (float)rnd.NextDouble() * 7f) + new Vector3(R(), R(), R()) * 3f;
					val17.angularVelocity = new Vector3(R(), R(), R()) * 6f;
					val15.AddComponent<BoxCollider>().size = Vector3.Max(value2.b.size * 0.8f, Vector3.one * 0.05f);
					float num6 = 30f + (float)rnd.NextDouble() * 10f;
					Object.Destroy((Object)val15, num6);
					Object.Destroy((Object)val14, num6 + 0.5f);
					num++;
				}
			}
			((Component)val4).gameObject.SetActive(false);
			Object.Destroy((Object)((Component)val4).gameObject, 0.1f);
			chunks[i] = null;
		}
		LODGroup val19 = (((Object)aircraft != (Object)null) ? ((Component)aircraft).GetComponent<LODGroup>() : null);
		if (!((Object)val19 != (Object)null) || gone.Count <= 0)
		{
			return;
		}
		LOD[] lODs = val19.GetLODs();
		for (int num7 = 0; num7 < lODs.Length; num7++)
		{
			lODs[num7].renderers = lODs[num7].renderers.Where((Renderer r) =>
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				//IL_000c: Expected Obj, but got Unknown
				return (Object)r != (Object)null && !gone.Contains(r);
			}).ToArray();
		}
		val19.SetLODs(lODs);
		float R()
		{
			return (float)(rnd.NextDouble() * 2.0 - 1.0);
		}
	}
}
