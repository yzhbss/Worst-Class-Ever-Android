using UnityEngine;

public class ToiletDoorConfig : MonoBehaviour
{
	[Tooltip("仅绑定旋转门轴；门内外寻路点单独配置，放在门轴外避免随门旋转。")]
	public Transform pivot;

	public Vector3 closedEuler;

	public float openAngle = -90f;

	[Tooltip("占用标牌在有人与无人位置之间完整移动的时间（秒），0 表示立即切换。")]
	[Min(0f)]
	public float occupancySignMoveDuration = 0.2f;

	[Tooltip("隔间内进入点，不得随旋转门轴移动。")]
	public Transform doorEnterPos;

	[Tooltip("门外等待和退出点，不得随旋转门轴移动。")]
	public Transform doorOutPos;
}
