using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ClaudeStrife.FestivalSkin
{
internal sealed class Lean : BaseMeshEffect
{
	public float Amount;

	private static readonly List<UIVertex> Verts = new List<UIVertex>();

	public override void ModifyMesh(VertexHelper vh)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		if (((UIBehaviour)this).IsActive() && Amount != 0f && vh.currentVertCount != 0)
		{
			Rect rect = ((RectTransform)((Component)this).transform).rect;
			float y = rect.center.y;
			Verts.Clear();
			vh.GetUIVertexStream(Verts);
			for (int i = 0; i < Verts.Count; i++)
			{
				UIVertex val = Verts[i];
				Vector3 position = val.position;
				position.x += (position.y - y) * Amount;
				val.position = position;
				Verts[i] = val;
			}
			vh.Clear();
			vh.AddUIVertexTriangleStream(Verts);
		}
	}

	public void Set(float amount)
	{
		if (!Mathf.Approximately(amount, Amount))
		{
			Amount = amount;
			if ((Object)(object)graphic != (Object)null)
			{
				graphic.SetVerticesDirty();
			}
		}
	}
}
}
