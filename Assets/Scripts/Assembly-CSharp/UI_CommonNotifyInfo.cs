using DG.Tweening;
using UnityEngine;

public class UI_CommonNotifyInfo : UILableCtrl
{
	private float curDuration;

	private Vector3 startPos;

	private float mSingleLineHeight;

	protected override void Initialize()
	{
		base.Initialize();
		startPos = base.transform.localPosition;
		mSingleLineHeight = ((RectTransform)base.transform).rect.height;
	}

	public void SetInfo(string desc, Sprite icon, float duration)
	{
		SetName(desc);
		m_Icon.SafeSetActive(icon != null);
		SetIcon(icon);
		curDuration = duration;
	}

	public void StartAnim()
	{
		if (m_TextName != null)
		{
			float size = Mathf.Max(mSingleLineHeight, Mathf.Ceil(m_TextName.preferredHeight) + 12f);
			((RectTransform)base.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size);
		}
		base.transform.DOKill();
		base.transform.localPosition = startPos + Vector3.down * 100f;
		base.transform.DOLocalMove(startPos, 0.5f);
	}

	protected override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		if (curDuration <= 0f && GetVisible())
		{
			SetVisible(value: false);
		}
		else
		{
			curDuration -= iDt;
		}
	}
}
