using System.Collections.Generic;
using UnityEngine;

namespace ClaudeStrife.FestivalSkin
{
internal sealed class MeshMaker
{
	private readonly List<Vector3> _v = new List<Vector3>();

	private readonly List<Color> _c = new List<Color>();

	private readonly List<int> _t = new List<int>();

	public void Clear()
	{
		_v.Clear();
		_c.Clear();
		_t.Clear();
	}

	public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		int count = _v.Count;
		_v.Add(a);
		_v.Add(b);
		_v.Add(c);
		_v.Add(d);
		_c.Add(Mats.V(ca));
		_c.Add(Mats.V(cb));
		_c.Add(Mats.V(cc));
		_c.Add(Mats.V(cd));
		_t.Add(count);
		_t.Add(count + 1);
		_t.Add(count + 2);
		_t.Add(count);
		_t.Add(count + 2);
		_t.Add(count + 3);
	}

	public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		Quad(a, b, c, d, col, col, col, col);
	}

	public void Tri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		int count = _v.Count;
		_v.Add(a);
		_v.Add(b);
		_v.Add(c);
		_c.Add(Mats.V(ca));
		_c.Add(Mats.V(cb));
		_c.Add(Mats.V(cc));
		_t.Add(count);
		_t.Add(count + 1);
		_t.Add(count + 2);
	}

	public Mesh Build(string name, Mesh into = null)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected Obj, but got Unknown
		Mesh val = into;
		if ((Object)(object)val == (Object)null)
		{
			val = new Mesh
			{
				name = name,
				hideFlags = (HideFlags)61
			};
		}
		else
		{
			val.Clear();
		}
		val.SetVertices(_v);
		val.SetColors(_c);
		val.SetTriangles(_t, 0);
		val.RecalculateBounds();
		return val;
	}
}
}
