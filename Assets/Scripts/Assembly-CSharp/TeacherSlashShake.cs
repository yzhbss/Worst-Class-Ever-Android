using System;
using UnityEngine;

[Serializable]
public sealed class TeacherSlashShake
{
	[InspectorName("时长（秒，0关闭）")]
	[Min(0f)]
	public float duration;

	[InspectorName("位移强度（米）")]
	[Min(0f)]
	public float position;

	[InspectorName("旋转强度（度）")]
	[Min(0f)]
	public float rotation;

	[InspectorName("频率")]
	[Min(1f)]
	public float frequency = 18.2f;
}
