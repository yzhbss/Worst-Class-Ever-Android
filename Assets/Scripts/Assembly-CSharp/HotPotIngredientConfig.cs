using UnityEngine;

public sealed class HotPotIngredientConfig : MonoBehaviour
{
	[Tooltip("食材根节点相对汤面的高度，按模型底部调整，避免模型沉入汤面。")]
	[Min(0f)]
	public float surfaceOffset = 0.03f;

	[Tooltip("食材水平半径，用于防止模型越过锅边。")]
	[Min(0f)]
	public float footprintRadius = 0.06f;
}
