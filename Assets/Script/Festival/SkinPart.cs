using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ClaudeStrife.FestivalSkin
{
internal abstract class SkinPart : MonoBehaviour
{
	protected readonly List<Renderer> Originals = new List<Renderer>();

	protected readonly List<Renderer> Ours = new List<Renderer>();

	protected bool Active;

	protected bool On
	{
		get
		{
			if (Active && Plugin.Enabled.Value)
			{
				return Mats.Ready;
			}
			return false;
		}
	}

	public virtual void Apply()
	{
		bool flag = On;
		foreach (Renderer original in Originals)
		{
			if ((Object)(object)original != (Object)null)
			{
				original.enabled = !flag;
			}
		}
		foreach (Renderer our in Ours)
		{
			if ((Object)(object)our != (Object)null)
			{
				our.enabled = flag;
			}
		}
	}

	protected void OnEnable()
	{
		Plugin.Parts.Add(this);
	}

	protected void OnDestroy()
	{
		Plugin.Parts.Remove(this);
	}

	protected MeshRenderer AddPiece(string name, Mesh mesh, Material mat, Vector3 pos, bool listed = true)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject(name)
		{
			layer = ((Component)this).gameObject.layer
		};
		val.transform.SetParent(((Component)this).transform, false);
		val.transform.localPosition = pos;
		val.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer val2 = val.AddComponent<MeshRenderer>();
		((Renderer)val2).sharedMaterial = mat;
		((Renderer)val2).shadowCastingMode = (ShadowCastingMode)0;
		((Renderer)val2).receiveShadows = false;
		((Renderer)val2).lightProbeUsage = (LightProbeUsage)0;
		((Renderer)val2).reflectionProbeUsage = (ReflectionProbeUsage)0;
		if (listed)
		{
			Ours.Add((Renderer)(object)val2);
		}
		return val2;
	}

	protected void Collect(Component root)
	{
		Renderer[] componentsInChildren = root.GetComponentsInChildren<Renderer>(true);
		foreach (Renderer val in componentsInChildren)
		{
			if (val is MeshRenderer || val is SkinnedMeshRenderer)
			{
				Originals.Add(val);
			}
		}
	}

	protected static Color Dark(Color c, float f)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		return new Color(c.r * f, c.g * f, c.b * f, 1f);
	}
}
}
