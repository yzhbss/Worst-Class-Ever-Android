using System;
using UnityEngine;

[CreateAssetMenu(fileName = "RadioExerciseShakeSetting", menuName = "Settings/RadioExerciseShakeSetting")]
public sealed class RadioExerciseShakeSetting : ScriptableObject
{
	[Serializable]
	public sealed class Tier
	{
		[InspectorName("位移幅度（米）")]
		[Min(0f)]
		[Tooltip("镜头在画面横纵平面上的峰值位移，以米为单位。0.05 就是 5 厘米。调大时画面摇动的距离更远，0 关闭横纵位移。推近距离单独填写。")]
		public float position;

		[InspectorName("旋转幅度（度）")]
		[Min(0f)]
		[Tooltip("视线相对原朝向的峰值夹角，以度为单位。填 3 就按 3 度转动，调大更晃眼，0 关闭旋转。")]
		public float rotation;

		[InspectorName("振动频率（Hz）")]
		[Min(1f)]
		[Tooltip("横向波形每秒振动几次。调大更密、更碎，调小更慢。例：20 Hz 表示每 0.05 秒完成一次往返。")]
		public float frequency;

		[InspectorName("单次振动时长（秒）")]
		[Min(0f)]
		[Tooltip("从一次重音开始，到横纵抖动停止的时间。调大能多抖几下，调小更干脆。X5 对每次重音分别计时，0 关闭本档全部振屏。")]
		public float duration;

		[InspectorName("纵向频率倍率")]
		[Min(0f)]
		[Tooltip("纵向频率等于振动频率乘这个值。1 表示横纵同速，1.5 表示纵向快一半。数值越大，上下抖动越密。")]
		public float verticalFrequencyRatio = 1.37f;

		[InspectorName("起振时间（秒）")]
		[Min(0f)]
		[Tooltip("从重音开始到达到所填峰值的时间。调小更干脆，调大更缓。0 表示立即达到峰值，上限为单次时长。")]
		public float attackSeconds = 0.025f;

		[InspectorName("起振曲线")]
		[Tooltip("横轴是从起振到峰值的进度，纵轴 0～1 是该时刻的幅度占比。抬高前半段会更早变强，压低则更柔。起点建议为 0，终点为 1。")]
		public AnimationCurve attack = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

		[InspectorName("衰减曲线")]
		[Tooltip("横轴是达到峰值后到抖动结束的进度，纵轴 0～1 是保留的幅度。抬高中段能让强震多持续一会，提早降到 0 会更快收住。")]
		public AnimationCurve decay = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

		[InspectorName("推近距离（米）")]
		[Min(0f)]
		[Tooltip("推近曲线到达 1 时，镜头沿视线向前移动的距离。0.1 表示 10 厘米。调大更有前冲感，0 关闭推近。")]
		public float pushDistance;

		[InspectorName("额外回弹时间（秒）")]
		[Min(0f)]
		[Tooltip("推近曲线的总时长等于单次振动时长加这个值。调大后前推和回位都更慢，0 表示推近与抖动同时结束。")]
		public float pushTailSeconds = 0.16f;

		[InspectorName("推近曲线")]
		[Tooltip("横轴 0～1 对应推近和回位的总时间，纵轴 0～1 表示所填推近距离的比例。把峰顶向左拖会更早到达最近点，拉宽峰顶会在近处停留更久。末点设 0 可平滑回位。")]
		public AnimationCurve pushCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(0.25f, 0.5f, MathF.PI, MathF.PI), new Keyframe(0.5f, 1f, 0f, 0f), new Keyframe(0.75f, 0.5f, -MathF.PI, -MathF.PI), new Keyframe(1f, 0f, 0f, 0f));

		public Tier(float position, float rotation, float duration, float frequency)
		{
			pushDistance = position;
			this.duration = duration;
			this.position = position;
			this.rotation = rotation;
			this.frequency = frequency;
		}
	}

	[Serializable]
	public struct Accent
	{
		[InspectorName("触发时间（秒）")]
		[Min(0f)]
		[Tooltip("从 X5 音效开始播放到这次重音触发的时间。调小会提前振，调大会延后振。到下一个重音时从头起振，每一击都使用 X5 填写的绝对幅度。")]
		public float seconds;

		public Accent(float seconds)
		{
			this.seconds = seconds;
		}
	}

	public Tier x1 = new Tier(0.04f, 1.8f, 0.14f, 18.2f);

	public Tier x2 = new Tier(0.06f, 2.2f, 0.17f, 18.1f);

	public Tier x3 = new Tier(0.09f, 2.8f, 0.2f, 18f);

	public Tier x4 = new Tier(0.12f, 3.5f, 0.2f, 18f);

	public Tier x5 = new Tier(0.15f, 4.2f, 0.12f, 18f)
	{
		pushTailSeconds = 0.04f
	};

	[InspectorName("X5 重音")]
	[Tooltip("每一项对应 X5 音效中的一次振动。增加项可多加一击，可单独调整每一击在音效内的时间。")]
	public Accent[] x5Accents = new Accent[4]
	{
		new Accent(0.02f),
		new Accent(0.19f),
		new Accent(0.53f),
		new Accent(0.725f)
	};

	public void ApplyKick(float elapsed, int tier, ref Vector3 offset, ref Quaternion rotation)
	{
		Tier tier2 = GetTier(tier);
		if (tier2 == null || tier2.duration <= 0f)
		{
			return;
		}
		if (tier == 5)
		{
			float num = -1f;
			Accent[] array = x5Accents;
			for (int i = 0; i < array.Length; i++)
			{
				Accent accent = array[i];
				if (accent.seconds <= elapsed)
				{
					num = Mathf.Max(num, accent.seconds);
				}
			}
			if (num < 0f)
			{
				return;
			}
			elapsed -= num;
		}
		float num2 = tier2.duration + tier2.pushTailSeconds;
		if (!(elapsed >= num2))
		{
			float z = Mathf.Clamp01(tier2.pushCurve.Evaluate(elapsed / num2)) * tier2.pushDistance;
			Vector2 vector = Vector2.zero;
			if (elapsed < tier2.duration)
			{
				float num3 = Mathf.Min(tier2.attackSeconds, tier2.duration);
				float num4 = elapsed - num3;
				float value = ((num4 < 0f) ? tier2.attack.Evaluate(elapsed / num3) : ((num4 == 0f) ? 1f : tier2.decay.Evaluate(num4 / (tier2.duration - num3))));
				vector = Vector2.ClampMagnitude(TeacherSwordFeedback.SampleImpactWave(num4, tier2.frequency, tier2.verticalFrequencyRatio), 1f) * Mathf.Clamp01(value);
			}
			offset += rotation * new Vector3(vector.x * tier2.position, vector.y * tier2.position, z);
			if (vector.sqrMagnitude > 0f)
			{
				rotation *= Quaternion.AngleAxis(vector.magnitude * tier2.rotation, new Vector3(vector.x, vector.y, 0f));
			}
		}
	}

	public Tier GetTier(int tier)
	{
		return tier switch
		{
			1 => x1, 
			2 => x2, 
			3 => x3, 
			4 => x4, 
			5 => x5, 
			_ => null, 
		};
	}
}
