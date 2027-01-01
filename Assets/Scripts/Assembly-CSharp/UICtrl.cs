using System;
using UnityEngine;

public class UICtrl : MonoObject
{
	private Animation animComp;

	private Action animCb;

	public bool isPlayAnim { get; protected set; }

	protected virtual void PlayAnim(string str, Action callback)
	{
		if (animComp == null)
		{
			animComp = GetComponent<Animation>();
		}
		if (animComp == null)
		{
			callback?.Invoke();
			return;
		}
		if (animComp.isPlaying)
		{
			if (!animComp.IsPlaying(str))
			{
				animCb = (Action)Delegate.Combine(animCb, callback);
			}
			return;
		}
		AnimationClip clip = animComp.GetClip(str);
		if (clip == null)
		{
			callback?.Invoke();
			return;
		}
		animCb = callback;
		MonoSingletonT<TimeManager>.Instance.DelayCall(clip.length, AnimCallBack);
		isPlayAnim = true;
		animComp.Play(str);
	}

	private void AnimCallBack(object param)
	{
		isPlayAnim = false;
		if (animCb != null)
		{
			animCb();
			animCb = null;
		}
	}
}
