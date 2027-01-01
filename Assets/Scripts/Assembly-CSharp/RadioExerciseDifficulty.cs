using System;
using UnityEngine;

[Serializable]
public class RadioExerciseDifficulty
{
	[InspectorName("起始四拍组")]
	[Min(1f)]
	public int firstGroup;

	[InspectorName("每节拍组")]
	[Tooltip("每节共 32 拍。4、8 表示题长，-4 表示休息四拍。")]
	public int[] pattern;

	[InspectorName("短题最少方向键数")]
	[Min(1f)]
	public int minArrows;

	[InspectorName("短题最多方向键数")]
	[Min(1f)]
	public int maxArrows;

	[InspectorName("长题最少方向键数")]
	[Min(1f)]
	public int longMinArrows;

	[InspectorName("长题最多方向键数")]
	[Min(1f)]
	public int longMaxArrows;
}
