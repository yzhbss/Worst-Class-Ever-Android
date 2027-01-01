using System;
using System.Collections.Generic;

[Serializable]
internal sealed class RoomRulePreset
{
	public string Id;

	public string Name;

	public List<RoomRuleValue> Values;
}
