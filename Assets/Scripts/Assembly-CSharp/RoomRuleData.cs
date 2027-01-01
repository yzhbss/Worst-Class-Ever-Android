using System;
using System.Collections.Generic;
using UnityEngine;
using cfg;

[Serializable]
public class RoomRuleData
{
	[Tooltip("非道具规则的唯一标识；Props 分类使用 ItemID，可将 RuleId 设为 None。")]
	public ERoomRuleId RuleId;

	[Tooltip("规则所属分类。")]
	public ERoomRuleCategory Category;

	[Tooltip("Props 分类对应的道具 ID，必须大于 0 且不重复；其他分类忽略该字段。")]
	public int ItemID;

	[Tooltip("非道具规则名称的多语言 Key；Props 分类自动读取 TbItem 中对应 ItemID 的 Name。")]
	public string NameKey;

	[Tooltip("规则使用的编辑控件类型。")]
	public ERoomRuleValueType ValueType;

	[Tooltip("滑动条最小值。")]
	public float MinValue;

	[Tooltip("滑动条最大值。")]
	public float MaxValue;

	[Tooltip("滑动条默认值。")]
	public float DefaultValue;

	[Tooltip("滑动条是否只允许整数。")]
	public bool WholeNumbers;

	[SerializeField]
	[InspectorName("是否为百分比")]
	[Tooltip("按百分数配置、显示和同步数值；GetCurrentFloatValue 读取时自动除以 100。")]
	private bool mIsPercentage;

	[Tooltip("下拉框显示项和实际值。")]
	public List<RoomRuleOption> Options = new List<RoomRuleOption>();

	public bool IsPercentage => mIsPercentage;

	public bool IsSeconds
	{
		get
		{
			if (Category != ERoomRuleCategory.Props)
			{
				if (RuleId != ERoomRuleId.ClassDuration && RuleId != ERoomRuleId.StudentJYJCSJ && RuleId != ERoomRuleId.StudentJYSJXZ && RuleId != ERoomRuleId.StudentQQLQCL && RuleId != ERoomRuleId.UseFBCD && RuleId != ERoomRuleId.UseSwordCD && RuleId != ERoomRuleId.TeacherEraserCooldown)
				{
					return RuleId == ERoomRuleId.TeacherVerticalCooldown;
				}
				return true;
			}
			return false;
		}
	}

	public string GetNameKey()
	{
		if (Category == ERoomRuleCategory.Props)
		{
			return Tables.TbItem?.GetOrDefault(ItemID)?.Name ?? string.Empty;
		}
		return NameKey;
	}
}
