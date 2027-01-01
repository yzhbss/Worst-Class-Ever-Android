using System;
using System.Collections.Generic;
using System.Globalization;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using cfg;

public sealed class CampusDeliveryFeedback : MaskableGraphic
{
	private sealed class Row
	{
		public Text item;

		public Text gain;

		public float gainWidth;

		public float itemWidth;

		public float itemScale;

		public string name;

		public string points;

		public int[] itemLetters;

		public int[] pointLetters;

		public int shown;

		public double nextLetter;

		public double letterInterval;

		public double confirmedAt;

		public bool Confirmed => confirmedAt >= 0.0;
	}

	private const float CloseTime = 0.65f;

	private const float CutTime = 0.75f;

	private const float OpenTime = 0.8f;

	private const float RevealTime = 2.2f;

	private const float BroadcastFadeTime = 0.2f;

	private const double Step = 0.8;

	private const double Beat = 0.1;

	private const double TimeEpsilon = 1E-06;

	private const float PopTime = 0.25f;

	private const float Hold = 2f;

	private const float Exit = 0.16f;

	private static readonly Color Gold = new Color32(byte.MaxValue, 208, 75, byte.MaxValue);

	private static readonly Color Paper = new Color32(byte.MaxValue, 253, 241, byte.MaxValue);

	private readonly Queue<(int id, float score)> remaining = new Queue<(int, float)>();

	private readonly List<Row> rows = new List<Row>();

	private readonly Stack<Row> pool = new Stack<Row>();

	private float iris;

	private double lineStarted;

	private double nextLine;

	private Tween animationTween;

	private UIBattleMainView hud;

	internal Action AfterDelivery;

	internal bool Closing { get; private set; }

	internal float PendingScore { get; private set; }

	internal void Play(CampusDelivery_S2C message, UIBattleMainView view)
	{
		hud = view;
		raycastTarget = false;
		base.gameObject.SetActive(value: true);
		if (message.score > 0f)
		{
			CampusDeliveryItem[] items = message.items;
			if (items != null && items.Length > 0 && hud != null && hud.OpeningFont != null)
			{
				Enqueue(message);
			}
		}
		animationTween?.Kill();
		ClearRows();
		Closing = true;
		CampusAudioLoop.BeginDelivery();
		iris = 0f;
		SetVerticesDirty();
		animationTween = DOTween.To(() => 0f, DrawTransition, 2.2f, 2.2f).SetEase(Ease.Linear).SetUpdate(isIndependentUpdate: true)
			.OnComplete(StartRows);
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ChagangDeliveryIris_sfx);
	}

	private void Enqueue(CampusDelivery_S2C message)
	{
		int num = 0;
		CampusDeliveryItem[] items = message.items;
		for (int i = 0; i < items.Length; i++)
		{
			CampusDeliveryItem campusDeliveryItem = items[i];
			num += campusDeliveryItem.points;
		}
		items = message.items;
		for (int i = 0; i < items.Length; i++)
		{
			CampusDeliveryItem campusDeliveryItem2 = items[i];
			remaining.Enqueue((campusDeliveryItem2.id, message.score * (float)campusDeliveryItem2.points / (float)num));
		}
		PendingScore += message.score;
	}

	private void DrawTransition(float time)
	{
		float num = time - 0.65f - 0.75f;
		if (Closing)
		{
			CampusAudioLoop.FadeOutBroadcasts(time / 0.2f);
		}
		if (num >= 0f)
		{
			CampusAudioLoop.ResumeBroadcasts(num / 0.2f);
		}
		Closing = time < 0.65f;
		float num2 = (Closing ? Mathf.SmoothStep(0f, 1f, time / 0.65f) : Mathf.SmoothStep(1f, 0f, (time - 0.65f - 0.75f) / 0.8f));
		if (iris != num2)
		{
			iris = num2;
			SetVerticesDirty();
		}
	}

	private void StartRows()
	{
		animationTween = null;
		if (remaining.Count == 0)
		{
			Complete();
			return;
		}
		nextLine = Time.unscaledTimeAsDouble;
		TickRows();
	}

	private void Update()
	{
		if (animationTween == null && Application.isPlaying)
		{
			TickRows();
		}
	}

	private void TickRows()
	{
		if (hud == null)
		{
			Complete();
			return;
		}
		try
		{
			double unscaledTimeAsDouble = Time.unscaledTimeAsDouble;
			if (remaining.Count > 0 && unscaledTimeAsDouble + 1E-06 >= nextLine && (rows.Count == 0 || rows[rows.Count - 1].Confirmed))
			{
				(int, float) tuple = remaining.Peek();
				Item orDefault = Tables.TbItem.GetOrDefault(tuple.Item1);
				string text = ((orDefault == null) ? tuple.Item1.ToString() : SingletonT<LocalizationMgr>.Instance.GetText(orDefault.Name));
				BeginLine(text, tuple.Item2, hud.OpeningFont, unscaledTimeAsDouble);
			}
			if (rows.Count > 0)
			{
				Row row = rows[rows.Count - 1];
				bool confirmed = row.Confirmed;
				AudioEvents audioEvents = AdvanceLine(row, unscaledTimeAsDouble);
				if (audioEvents != AudioEvents.None)
				{
					MonoSingletonT<AudioManager>.Instance.PlayOneShot(audioEvents);
				}
				if (!confirmed && row.Confirmed && MonoSingletonT<ClassroomManager>.Instance.classing)
				{
					hud.OnTrickCountChanged();
				}
				DrawRows(unscaledTimeAsDouble);
			}
			if (remaining.Count == 0 && rows.Count == 0)
			{
				Complete();
			}
		}
		catch (Exception exception)
		{
			Debug.LogException(exception);
			Complete();
		}
	}

	private void Complete()
	{
		Action afterDelivery = AfterDelivery;
		base.gameObject.SetActive(value: false);
		afterDelivery?.Invoke();
	}

	private void BeginLine(string name, float score, Font font, double now)
	{
		Row row = ((pool.Count == 0) ? MakeRow() : pool.Pop());
		Text item = row.item;
		Font font2 = (row.gain.font = font);
		item.font = font2;
		row.item.SetLocalizedContent(name);
		row.gain.text = $"+{score:0.##}";
		Measure(row);
		row.name = name;
		row.points = row.gain.text;
		row.itemLetters = Array.FindAll(StringInfo.ParseCombiningCharacters(name), (int i) => !char.IsWhiteSpace(name, i));
		row.pointLetters = StringInfo.ParseCombiningCharacters(row.points);
		Text item2 = row.item;
		string text = (row.gain.text = string.Empty);
		item2.text = text;
		row.letterInterval = Math.Min(0.1, 0.55 / (double)(row.itemLetters.Length + row.pointLetters.Length));
		row.shown = 0;
		row.confirmedAt = -1.0;
		row.nextLetter = (lineStarted = now);
		nextLine = now + 0.8;
		rows.Add(row);
	}

	private AudioEvents AdvanceLine(Row row, double now)
	{
		if (row.Confirmed || now + 1E-06 < row.nextLetter)
		{
			return AudioEvents.None;
		}
		if (row.shown < row.itemLetters.Length + row.pointLetters.Length)
		{
			int num = row.shown++;
			bool num2 = num < row.itemLetters.Length;
			if (!num2)
			{
				num -= row.itemLetters.Length;
			}
			Text text = (num2 ? row.item : row.gain);
			string text2 = (num2 ? row.name : row.points);
			int[] array = (num2 ? row.itemLetters : row.pointLetters);
			text.text = ((num + 1 == array.Length) ? text2 : text2.Substring(0, array[num + 1]));
			row.nextLetter = now + row.letterInterval;
			return AudioEvents.sfx_ChagangDeliveryTyping_sfx;
		}
		row.confirmedAt = now;
		nextLine = Math.Max(nextLine, now + 0.25);
		(int, float) tuple = remaining.Dequeue();
		PendingScore = ((remaining.Count == 0) ? 0f : Mathf.Max(0f, PendingScore - tuple.Item2));
		return AudioEvents.sfx_ChagangDeliveryConfirm_sfx;
	}

	private static void Measure(Row row)
	{
		row.gainWidth = row.gain.preferredWidth;
		float num = Mathf.Max(1f, row.item.preferredWidth);
		row.itemWidth = Mathf.Min(420f, num);
		row.itemScale = row.itemWidth / num;
	}

	private Row MakeRow()
	{
		return new Row
		{
			item = Label("Item", 48, TextAnchor.MiddleLeft),
			gain = Label("Points", 60, TextAnchor.MiddleLeft)
		};
	}

	private Text Label(string label, int size, TextAnchor anchor)
	{
		GameObject obj = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		Text component = obj.GetComponent<Text>();
		component.fontSize = size;
		component.fontStyle = FontStyle.Bold;
		component.alignment = anchor;
		component.horizontalOverflow = HorizontalWrapMode.Overflow;
		component.verticalOverflow = VerticalWrapMode.Overflow;
		component.raycastTarget = false;
		component.supportRichText = false;
		Outline outline = obj.AddComponent<Outline>();
		outline.effectColor = new Color32(29, 20, 17, 225);
		outline.effectDistance = new Vector2(2f, -2f);
		Shadow shadow = obj.AddComponent<Shadow>();
		shadow.effectColor = new Color32(25, 16, 12, 130);
		shadow.effectDistance = new Vector2(0f, -3f);
		component.enabled = false;
		return component;
	}

	private void DrawRows(double now)
	{
		Rect rect = base.rectTransform.rect;
		float num = Mathf.Min(rect.width / 1920f, rect.height / 1080f);
		float num2 = rect.height * 0.135f;
		if (hud != null && hud.HasBackpackBar)
		{
			num2 = Mathf.Max(num2, 180f * num);
		}
		float num3 = (float)(now - lineStarted);
		float num4 = ((remaining.Count != 0 && rows[rows.Count - 1].Confirmed) ? Mathf.SmoothStep(0f, 1f, 1f - (float)(nextLine - now) / 0.15f) : 0f);
		for (int num5 = rows.Count - 1; num5 >= 0; num5--)
		{
			Row row = rows[num5];
			int num6 = rows.Count - 1 - num5;
			float num7 = (row.Confirmed ? ((float)(now - row.confirmedAt)) : 0f);
			float num8 = ((num6 == 0) ? Mathf.SmoothStep(0f, 1f, (num7 - 2f) / 0.16f) : Mathf.SmoothStep(0f, 1f, (num3 - 0.49f) / 0.16f));
			if (num6 > 1 || num8 >= 1f)
			{
				Recycle(row);
				rows.RemoveAt(num5);
			}
			else
			{
				float num9 = ((num6 == 0) ? num4 : 1f);
				float alpha = (1f - num8) * (1f - 0.34f * num9);
				float num10 = num2 - rect.height * 0.5f + (70f * num9 + 9f * num8) * num;
				if (num6 == 0)
				{
					num10 -= 9f * (1f - Mathf.SmoothStep(0f, 1f, num3 / 0.14f)) * num;
				}
				float punch = (row.Confirmed ? (1f - Mathf.Clamp01(num7 / 0.25f)) : 0f);
				Place(row, num10, num * (1f - 0.22f * num9), alpha, punch);
			}
		}
	}

	private static void Place(Row row, float y, float k, float alpha, float punch)
	{
		float num = row.itemWidth + 26f + row.gainWidth;
		PlaceText(row.item, Paper, alpha, (row.itemWidth - num) * 0.5f * k, y, row.itemWidth / row.itemScale, k * row.itemScale * (1f + 0.1f * punch));
		PlaceText(row.gain, Gold, (row.gain.text.Length > 0) ? alpha : 0f, (num - row.gainWidth) * 0.5f * k, y, row.gainWidth, k * (1f + 0.25f * punch));
	}

	private static void PlaceText(Text text, Color tint, float alpha, float x, float y, float width, float scale)
	{
		text.enabled = alpha > 0f;
		if (text.enabled)
		{
			tint.a = alpha;
			text.color = tint;
			RectTransform obj = text.rectTransform;
			obj.sizeDelta = new Vector2(width, 72f);
			obj.anchoredPosition = new Vector2(x, y);
			obj.localScale = Vector3.one * scale;
		}
	}

	protected override void OnPopulateMesh(VertexHelper mesh)
	{
		mesh.Clear();
		if (iris > 0f)
		{
			DrawAperture(mesh, base.rectTransform.rect, iris);
		}
	}

	private static void DrawAperture(VertexHelper mesh, Rect rect, float closed)
	{
		float num = rect.size.magnitude * 0.505f;
		float num2 = num * (1f - closed);
		if (num2 <= 1f)
		{
			mesh.AddVert(rect.min, Color.black, Vector2.zero);
			mesh.AddVert(new Vector2(rect.xMin, rect.yMax), Color.black, Vector2.zero);
			mesh.AddVert(rect.max, Color.black, Vector2.zero);
			mesh.AddVert(new Vector2(rect.xMax, rect.yMin), Color.black, Vector2.zero);
			mesh.AddTriangle(0, 1, 2);
			mesh.AddTriangle(0, 2, 3);
			return;
		}
		for (int i = 0; i < 256; i++)
		{
			float f = (float)i * (MathF.PI / 128f);
			Vector2 vector5 = new Vector2(Mathf.Cos(f), Mathf.Sin(f));
			mesh.AddVert(rect.center + vector5 * (num2 - 1f), Color.clear, Vector2.zero);
			mesh.AddVert(rect.center + vector5 * num2, Color.black, Vector2.zero);
			mesh.AddVert(rect.center + vector5 * num, Color.black, Vector2.zero);
		}
		for (int j = 0; j < 768; j += 3)
		{
			int num3 = (j + 3) % 768;
			for (int k = 0; k < 2; k++)
			{
				mesh.AddTriangle(j + k, num3 + k, j + k + 1);
				mesh.AddTriangle(j + k + 1, num3 + k, num3 + k + 1);
			}
		}
	}

	private void Recycle(Row row)
	{
		Text item = row.item;
		bool flag = (row.gain.enabled = false);
		item.enabled = flag;
		row.name = (row.points = null);
		row.itemLetters = (row.pointLetters = null);
		pool.Push(row);
	}

	private void ClearRows()
	{
		foreach (Row row in rows)
		{
			Recycle(row);
		}
		rows.Clear();
	}

	protected override void OnDisable()
	{
		animationTween?.Kill();
		animationTween = null;
		Closing = false;
		CampusAudioLoop.ResumeBroadcasts(1f);
		PendingScore = (iris = 0f);
		remaining.Clear();
		ClearRows();
		AfterDelivery = null;
		hud = null;
		base.OnDisable();
	}
}
