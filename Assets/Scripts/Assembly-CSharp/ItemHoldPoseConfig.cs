using UnityEngine;

[DisallowMultipleComponent]
public sealed class ItemHoldPoseConfig : MonoBehaviour
{
	[Tooltip("挂在道具的 ObjectModel 节点。单手沿用原来的动画逻辑；双手离座后仍保持持物姿势。物品位置仍由 HandPos 决定。")]
	public ItemHoldPose holdPose;
}
