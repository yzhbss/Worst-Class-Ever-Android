using UnityEngine;

public class TeachingPlanConfig : MonoBehaviour
{
	[Header("长按时间")]
	public float holdTime = 3f;

	[Header("体力恢复")]
	public float energyRecovery = 5f;

	[Header("冷却时间")]
	public float coolDown = 10f;

	[Header("衰减速度")]
	public float reduceSpeed = 0.5f;
}
