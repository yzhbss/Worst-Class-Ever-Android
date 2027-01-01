using UnityEngine;

public class VendingMachineConfig : MonoBehaviour
{
	[Tooltip("其余关卡使用的固定随机池。操场和查岗按操场配置读取售货机池，人数倍率另算。")]
	public int randomPoolID;

	[Min(0.01f)]
	[Tooltip("垃圾桶盖单程开合时长（秒）。")]
	public float trashCanLidMoveDuration = 0.25f;

	public int GetRandomPoolId(int floor, int studentCount)
	{
		if (floor == 15)
		{
			floor = 1;
		}
		if (!ClassroomManager.IsPlaygroundFloor(floor))
		{
			return randomPoolID;
		}
		return StudentRandomPoolIds.GetExistingId(floor, studentCount, 1);
	}
}
