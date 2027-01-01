using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class LightGroupConfig : MonoBehaviour
{
	[Tooltip("跨场景寝室标识，与 DormitoryRoomConfig 一致，例如 7F_A；留空不控制 NPC。")]
	public string roomId;

	public List<Light> lights = new List<Light>();

	public bool initialOn => roomId?.Trim() switch
	{
		"1" => ConfigManager.GameSetting.DormitoryRoom1InitialLightOn, 
		"2" => ConfigManager.GameSetting.DormitoryRoom2InitialLightOn, 
		"3" => ConfigManager.GameSetting.DormitoryRoom3InitialLightOn, 
		"4" => ConfigManager.GameSetting.DormitoryRoom4InitialLightOn, 
		_ => true, 
	};
}
