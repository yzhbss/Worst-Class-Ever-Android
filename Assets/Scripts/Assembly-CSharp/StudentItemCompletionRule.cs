using UnityEngine;

public enum StudentItemCompletionRule
{
	[InspectorName("耐久用尽或主动投出")]
	DurabilityOrThrow = 0,
	[InspectorName("耐久用尽")]
	DurabilityDepleted = 1,
	[InspectorName("主动投出")]
	Thrown = 2,
	[InspectorName("手动通知")]
	Manual = 3
}
