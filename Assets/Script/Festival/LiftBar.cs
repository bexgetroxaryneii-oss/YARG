using UnityEngine;
using YARG.Core.Chart;
using YARG.Gameplay.Player;
using YARG.Gameplay.Visuals;

namespace ClaudeStrife.FestivalSkin
{
internal sealed class LiftBar : SkinPart
{
	private static readonly MeshMaker Maker = new MeshMaker();

	private static GuitarNote _markedFor;

	private static bool _marked;

	private Mesh _mesh;

	private bool _lift;

	private float _len;

	private float _start;

	private Color _color = Color.white;

	private SustainState _state;

	private bool _built;

	private bool _dirty;

	/// <summary>An open note's long note spans the highway: this much of its width (world units).</summary>
	private const float OPEN_WIDTH = 1.86f;

	private bool _open;

	public void Begin(float len)
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Expected Obj, but got Unknown
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		if (!_built)
		{
			_built = true;
			MeshRenderer component = ((Component)this).GetComponent<MeshRenderer>();
			if ((Object)(object)component != (Object)null)
			{
				Originals.Add((Renderer)(object)component);
			}
			_mesh = new Mesh
			{
				name = "Festival Lift Bar",
				hideFlags = (HideFlags)61
			};
			_mesh.MarkDynamic();
			AddPiece("Festival Lift Bar", _mesh, Mats.Blend, Vector3.zero);
		}
		FiveFretGuitarNoteElement componentInParent = ((Component)this).GetComponentInParent<FiveFretGuitarNoteElement>(true);
		GuitarNote val = (((Object)(object)componentInParent != (Object)null) ? ((NoteElement<GuitarNote, FiveFretGuitarPlayer>)(object)componentInParent).NoteRef : null);
		// iOS port: open notes' long notes too (as a full-width bar), instead of the theme's grey one.
		bool open = val != null && val.Fret == (int)FiveFretGuitarFret.Open;
		Active = Mats.Ready && val != null && (val.Fret >= 1 && val.Fret <= 5 || open) && len > 0.01f;
		_lift = Active && !open && val.IsTap && ((((ChartEvent)val).TickLength & 1) == 1 || !Marked(val));
		_open = Active && open;
		foreach (Renderer our in Ours)
		{
			if ((Object)(object)our != (Object)null)
			{
				our.transform.localScale = Vector3.one;
			}
		}
		_len = len;
		_start = 0f;
		_state = (SustainState)0;
		_dirty = true;
		Apply();
	}

	private static bool Marked(GuitarNote note)
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		GuitarNote val = note;
		for (int i = 0; i < 200000; i++)
		{
			if (((Note<GuitarNote>)(object)val).PreviousNote == null)
			{
				break;
			}
			val = ((Note<GuitarNote>)(object)val).PreviousNote;
		}
		if (val == _markedFor)
		{
			return _marked;
		}
		_markedFor = val;
		_marked = false;
		GuitarNote val2 = val;
		while (val2 != null && !_marked)
		{
			var enumerator = ((Note<GuitarNote>)(object)val2).AllNotes.GetEnumerator();
			while (enumerator.MoveNext())
			{
				GuitarNote current = enumerator.Current;
				if (current.IsTap && (((ChartEvent)current).TickLength & 1) == 1)
				{
					_marked = true;
					break;
				}
			}
			val2 = ((Note<GuitarNote>)(object)val2).NextNote;
		}
		return _marked;
	}

	public void SetState(SustainState state, Color c)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		if (_state != state || c != _color)
		{
			_dirty = true;
		}
		_state = state;
		_color = c;
	}

	private void LateUpdate()
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Invalid comparison between Unknown and I4
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Invalid comparison between Unknown and I4
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Invalid comparison between Unknown and I4
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		if (!On)
		{
			return;
		}
		// iOS port: whether held or let go, nothing past the frets is drawn (portrait shows the
		// board below them).
		if ((int)_state == 1 || (int)_state == 2)
		{
			float num = 0f - ((Component)this).transform.parent.localPosition.z + -2f;
			if (Mathf.Abs(num - _start) > 0.0005f)
			{
				_start = num;
				_dirty = true;
			}
		}
		if (_dirty)
		{
			_dirty = false;
			Maker.Clear();
			Color c = _color;
			float bright = 1f;
			float alpha = 1f;
			if ((int)_state == 1)
			{
				bright = 1.35f;
			}
			else if ((int)_state == 2)
			{
				c = new Color(0.4f, 0.4f, 0.46f, 1f);
				alpha = 0.55f;
			}
			// iOS port: once a held note has been played through, nothing is left to draw (its
			// end would otherwise slide on past the frets, which portrait shows).
			if (_open)
			{
				alpha *= 0.45f; // A full-width bar: see-through, so the highway still shows.
			}
			if (_start < _len - 0.001f)
			{
				Shapes.LiftBar(Maker, _start, _len, c, bright, alpha, _lift);
			}
			Maker.Build(null, _mesh);
			// iOS port: an open note's bar is stretched sideways to span the highway (the
			// sustain line object may itself be scaled, so measure in world units).
			if (_open && Ours.Count > 0 && (Object)(object)Ours[0] != (Object)null && _mesh.bounds.size.x > 0.001f)
			{
				var piece = Ours[0].transform;
				float parentScale = piece.parent != null ? Mathf.Abs(piece.parent.lossyScale.x) : 1f;
				float trackScale = 1f;
				var player = ((Component)this).GetComponentInParent<FiveFretGuitarPlayer>();
				if ((Object)(object)player != (Object)null)
				{
					trackScale = Mathf.Abs(((Component)player).transform.lossyScale.x);
				}
				float x = OPEN_WIDTH * trackScale / Mathf.Max(0.0001f, _mesh.bounds.size.x * parentScale);
				piece.localScale = new Vector3(x, 1f, 1f);
			}
		}
	}

	public LiftBar()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
	}
}
}
