using UnityEngine;

namespace WorstClassEver.Music
{
	public sealed class MusicBeatSettings : ScriptableObject
	{
		[Header("节拍")]
		[SerializeField]
		[Min(1f)]
		private float beatsPerMinute = 130f;

		[SerializeField]
		[Min(0.25f)]
		private float beatsPerCycle = 1f;

		[SerializeField]
		[Tooltip("正值让重拍延后，负值让重拍提前。单位为秒。")]
		private float phaseOffsetSeconds = 0.07f;

		[Header("角色缩放")]
		[SerializeField]
		[Tooltip("X 为压扁下限，Y 为拉长上限。")]
		private Vector2 heightRange = new Vector2(0.7f, 1.1f);

		[SerializeField]
		[Tooltip("压扁时自动变宽，拉长时自动收窄，保持三轴缩放倍率的乘积为 1。")]
		private bool preserveVolume = true;

		[SerializeField]
		[Tooltip("X 为收窄下限，Y 为变宽上限。")]
		private Vector2 widthRange = new Vector2(0.5f, 1.4f);

		[SerializeField]
		private AnimationCurve heightCurve;

		[SerializeField]
		private AnimationCurve widthCurve;

		[Header("本地相机")]
		[SerializeField]
		[Min(0f)]
		[Tooltip("静止时相机俯仰的最大幅度，单位为度。走动和快速转向时自动减弱，设为 0 可关闭。")]
		private float cameraNodDegrees = 0.16f;

		[Header("车外")]
		[SerializeField]
		[Range(0f, 1f)]
		[Tooltip("车外角色缩放和镜头点头相对于车内的幅度。")]
		private float outsideBeatStrength = 0.6f;

		internal float OutsideBeatStrength => outsideBeatStrength;

		internal Vector4 Evaluate(int milliseconds)
		{
			return Dance.Sample(milliseconds, beatsPerMinute, beatsPerCycle, phaseOffsetSeconds, heightRange, widthRange, heightCurve, widthCurve, cameraNodDegrees, preserveVolume);
		}
	}
}
