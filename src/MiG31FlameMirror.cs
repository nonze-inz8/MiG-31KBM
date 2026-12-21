using UnityEngine;

namespace MiG31;

public class MiG31FlameMirror : MonoBehaviour
{
	public Renderer src;

	public Renderer dst;

	private void LateUpdate()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected Obj, but got Unknown
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Expected Obj, but got Unknown
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Expected Obj, but got Unknown
		//IL_0089: Expected Obj, but got Unknown
		if (!((Object)src == (Object)null) && !((Object)dst == (Object)null))
		{
			if (dst.enabled != src.enabled)
			{
				dst.enabled = src.enabled;
			}
			if (src.enabled && (Object)dst.sharedMaterial != (Object)src.sharedMaterial)
			{
				dst.sharedMaterial = src.sharedMaterial;
			}
		}
	}
}
