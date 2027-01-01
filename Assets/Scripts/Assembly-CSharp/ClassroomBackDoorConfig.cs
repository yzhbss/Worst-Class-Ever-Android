using UnityEngine;

[DisallowMultipleComponent]
public sealed class ClassroomBackDoorConfig : MonoBehaviour
{
	[Tooltip("手动模式只在课中开关。预备开门模式在准备和结算时打开。上课开门模式在正式上课时打开一次，其余阶段关闭。")]
	public ClassroomDoorBehavior behavior;

	[Tooltip("实际旋转的门轴，不填则旋转 Unit 本身。场景中按关闭姿态摆放。")]
	public Transform doorPivot;

	[Tooltip("作为校门报警器开关时，仅允许老师启用一次。")]
	public bool teacherOnly;

	[Tooltip("相对关闭姿态的局部 Y 轴角度，正负值决定开门方向。")]
	public float openAngle = 93.1f;
}
