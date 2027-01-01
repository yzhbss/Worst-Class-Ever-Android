using System.Collections.Generic;
using UnityEngine;

public class HotPotConfig : MonoBehaviour
{
	public ObjectModel potUnit;

	[SerializeField]
	[Tooltip("正式火锅使用 GameSetting 的烹煮区域半径。")]
	private bool useGameSettingRadius = true;

	[SerializeField]
	[Min(0.01f)]
	[Tooltip("其他尺寸的备份模型使用自己的烹煮区域半径。")]
	private float alternateRadius = 0.35f;

	public List<TableConfig> seats = new List<TableConfig>();

	public bool hideWhileCooking = true;

	[Min(0f)]
	public int cookedFxID;

	public bool playCookedSound;

	public AudioEvents cookedSound;

	public float radius
	{
		get
		{
			if (!useGameSettingRadius)
			{
				return alternateRadius;
			}
			return ConfigManager.GameSetting.HotPotCookingAreaRadius;
		}
	}
}
