using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "StudentNPCArtBehaviorPool", menuName = "School/Student NPC Art Behavior Pool")]
public sealed class StudentNPCArtBehaviorPool : StudentNPCBehaviorPool
{
	[SerializeField]
	[Min(1f)]
	[InspectorName("每幅素描最短绘画时间（秒）")]
	private float minSketchSeconds = 10f;

	[FormerlySerializedAs("sketchSeconds")]
	[SerializeField]
	[Min(1f)]
	[InspectorName("每幅素描最长绘画时间（秒）")]
	private float maxSketchSeconds = 30f;

	internal float SampleSketchSeconds()
	{
		float num = Mathf.Max(1f, minSketchSeconds);
		return Random.Range(num, Mathf.Max(num, maxSketchSeconds));
	}

	public override StudentNPCBehaviorDefinition GetRandomAvailableBehavior(StudentNPCBehaviorDefinition previousBehavior, StudentNPCComponent requester)
	{
		DoodleBoardComponent doodleBoardComponent = requester?.TargetChair?.config?.DrawingBoard;
		if (doodleBoardComponent == null || !doodleBoardComponent.CanViewNpcSketch(requester.owner))
		{
			return null;
		}
		if (previousBehavior != null && previousBehavior.BehaviorType == StudentNPCBehaviorType.InspectSketch)
		{
			if (requester.FindNearbyTeacher() == null)
			{
				return SelectBehavior(null, requester, (StudentNPCBehaviorType type) => type == StudentNPCBehaviorType.LookAround);
			}
			return SelectBehavior(null, requester, (StudentNPCBehaviorType type) => type == StudentNPCBehaviorType.LookTeacher || type == StudentNPCBehaviorType.LookAround);
		}
		if ((previousBehavior != null && previousBehavior.BehaviorType == StudentNPCBehaviorType.Sketch) || doodleBoardComponent.State.IsComplete(prank: false))
		{
			return SelectBehavior(null, requester, (StudentNPCBehaviorType type) => type == StudentNPCBehaviorType.InspectSketch);
		}
		return SelectBehavior(null, requester, (StudentNPCBehaviorType type) => type == StudentNPCBehaviorType.Sketch);
	}
}
