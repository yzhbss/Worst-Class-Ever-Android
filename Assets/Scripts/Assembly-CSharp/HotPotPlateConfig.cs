using UnityEngine;

public class HotPotPlateConfig : MonoBehaviour
{
	public int foodID;

	public int foodCount => foodID switch
	{
		6031 => ConfigManager.LevelSceneSetting.cabbagePortions, 
		6032 => ConfigManager.LevelSceneSetting.beefPortions, 
		6033 => ConfigManager.LevelSceneSetting.meatballPortions, 
		6034 => ConfigManager.LevelSceneSetting.lotusPortions, 
		6035 => ConfigManager.LevelSceneSetting.luncheonMeatPortions, 
		6036 => ConfigManager.LevelSceneSetting.mushroomPortions, 
		_ => 0, 
	};
}
