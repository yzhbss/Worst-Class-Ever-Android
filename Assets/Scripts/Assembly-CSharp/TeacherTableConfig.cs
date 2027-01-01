using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class TeacherTableConfig : TableConfig
{
	[Tooltip("每次正式上课生成道具时使用的随机池，每个池抽取一次。")]
	public List<int> initialRandomPoolIds = new List<int>();

	[Tooltip("抽屉补货使用的随机池，0 表示不补货。")]
	[Min(0f)]
	public int refillRandomPoolId;

	public override List<int> GetInitialRandomPoolIds()
	{
		return initialRandomPoolIds ?? new List<int>();
	}

	public override int GetRefillRandomPoolId()
	{
		return refillRandomPoolId;
	}

	private void Reset()
	{
		allowNPCSit = false;
	}
}
