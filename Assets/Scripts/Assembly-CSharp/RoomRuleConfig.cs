using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "RoomRuleConfig", menuName = "Room/Room Rule Config")]
public class RoomRuleConfig : ScriptableObject
{
	[SerializeField]
	[Tooltip("规则面板的全部规则数据。")]
	private List<RoomRuleData> mRules = new List<RoomRuleData>();

	public IReadOnlyList<RoomRuleData> Rules => mRules;

	public List<RoomRuleData> GetRulesInCategory(ERoomRuleCategory category)
	{
		List<RoomRuleData> list = new List<RoomRuleData>();
		for (int i = 0; i < mRules.Count; i++)
		{
			if (mRules[i] != null && mRules[i].Category == category)
			{
				list.Add(mRules[i]);
			}
		}
		return list;
	}

	public void ReorderCategoryRules(ERoomRuleCategory category, IReadOnlyList<RoomRuleData> orderedRules)
	{
		if (orderedRules == null)
		{
			return;
		}
		int num = 0;
		for (int i = 0; i < mRules.Count; i++)
		{
			if (mRules[i] != null && mRules[i].Category == category)
			{
				num++;
			}
		}
		if (num != orderedRules.Count)
		{
			return;
		}
		int num2 = 0;
		for (int j = 0; j < mRules.Count; j++)
		{
			if (mRules[j] != null && mRules[j].Category == category)
			{
				mRules[j] = orderedRules[num2++];
			}
		}
	}
}
