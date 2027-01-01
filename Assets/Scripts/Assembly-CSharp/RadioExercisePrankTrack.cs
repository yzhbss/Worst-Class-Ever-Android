using System;
using UnityEngine;

[Serializable]
public sealed class RadioExercisePrankTrack
{
	[InspectorName("曲目")]
	public AudioEvents music;

	[InspectorName("首拍（秒）")]
	public float firstBeatSeconds;

	[InspectorName("循环起点（秒）")]
	public float loopStartSeconds;

	[InspectorName("循环长度（秒）")]
	public float loopSeconds;

	[InspectorName("每分钟拍数（0 沿用正常操）")]
	public float bpm;
}
