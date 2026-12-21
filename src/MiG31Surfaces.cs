using UnityEngine;

namespace MiG31;

public class MiG31Surfaces : MonoBehaviour
{
	public Aircraft aircraft;

	public Transform[] pivots;

	public int[] kinds;

	public float[] sides;

	public float[] speeds;

	public UnitPart[] parts;

	public Quaternion[] rest;

	private float[] cur;

	private void LateUpdate()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected Obj, but got Unknown
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Invalid comparison between Unknown and I4
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Invalid comparison between Unknown and I4
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Expected Obj, but got Unknown
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Expected Obj, but got Unknown
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)aircraft == (Object)null || pivots == null)
		{
			return;
		}
		ControlInputs inputs = aircraft.GetInputs();
		if (inputs == null)
		{
			return;
		}
		if (cur == null || cur.Length != pivots.Length)
		{
			cur = new float[pivots.Length];
		}
		GearState gearState = aircraft.gearState;
		bool num = (int)gearState == 2 || (int)gearState == 4;
		float num2 = Mathf.Clamp01(1f - (((Unit)aircraft).speed - 100f) / 30f);
		float num3 = Mathf.Max(num ? 1f : 0f, num2);
		float deltaTime = Time.deltaTime;
		for (int i = 0; i < pivots.Length; i++)
		{
			Transform val = pivots[i];
			if (!((Object)val == (Object)null) && (!((Object)parts[i] != (Object)null) || !parts[i].IsDetached()))
			{
				float num4 = sides[i];
				float num5 = kinds[i] switch
				{
					0 => inputs.pitch * -25f + inputs.roll * 8f * num4, 
					1 => inputs.pitch * 10f, 
					2 => inputs.yaw * -25f, 
					3 => inputs.roll * 20f * num4 - num3 * 25f, 
					_ => num3 * 22f, 
				};
				cur[i] = Mathf.MoveTowards(cur[i], num5, speeds[i] * deltaTime);
				val.localRotation = rest[i] * Quaternion.AngleAxis(cur[i], Vector3.right);
			}
		}
	}
}
