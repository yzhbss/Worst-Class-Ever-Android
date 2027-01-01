using UnityEngine;

[DisallowMultipleComponent]
public sealed class StudentItemCompletionConfig : MonoBehaviour
{
	[Tooltip("挂在道具的 ObjectModel 节点。强制掉落、放回和回收不会完成使用。")]
	public StudentItemCompletionRule completionRule;
}
