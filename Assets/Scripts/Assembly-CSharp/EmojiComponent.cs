using UnityEngine;

public class EmojiComponent : UnitComponent
{
	private int emojiLayerIndex;

	public Animator animator;

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		animator = obj.GetComponentInChildren<Animator>();
		if (base.owner.IsTeacher)
		{
			emojiLayerIndex = animator.GetLayerIndex("EmojiLayer");
			animator.Play("Emoji", emojiLayerIndex, 0.1f);
		}
	}
}
