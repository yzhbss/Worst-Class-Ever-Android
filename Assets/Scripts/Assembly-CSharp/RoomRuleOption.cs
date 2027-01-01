using System;
using UnityEngine;

[Serializable]
public class RoomRuleOption
{
	[Tooltip("下拉项显示文本对应的多语言 Key。")]
	public string DisplayKey;

	[Tooltip("下拉项实际保存的值。")]
	public string Value;
}
