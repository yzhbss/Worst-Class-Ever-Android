using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class UIInterectItemCtrl : UILableCtrl
{
	public RectTransform content;

	public UIKeyBindCtrl keyBindCtrl;

	public Image imageProgress;

	public bool downResp;

	public bool needHoldCheck;

	public float needHoldTime;

	private float currentHold;

	private bool haveDown;

	[SerializeField]
	private Text mDesPreTxt;

	[SerializeField]
	private GameObject mProgressRoot;

	private bool holdTriggered;

	private int visualFrame = -1;

	private string displayedDescription;

	private string displayedPrefix;

	public eCmdType cmdType { get; private set; }

	protected override void Initialize()
	{
		base.Initialize();
	}

	protected override void OnActive()
	{
		base.OnActive();
		MsgCenter.Register(151, UpdateKeyCtrl);
		MsgCenter.Register(292, UpdateKeyCtrl);
		holdTriggered = false;
	}

	protected override void OnPassive()
	{
		base.OnPassive();
		MsgCenter.UnRegister(151, this);
		MsgCenter.UnRegister(292, this);
		holdTriggered = false;
	}

	private void UpdateKeyCtrl()
	{
		keyBindCtrl.updateKeyShow();
	}

	public void InitInterectItem(InterectData data)
	{
		cmdType = data.cmdType;
		eCmdType eCmdType2 = data.displayCommand ?? data.cmdType;
		int num;
		if (visualFrame == Time.frameCount)
		{
			num = ((!GetVisible()) ? 1 : 0);
			if (num == 0 && keyBindCtrl.cmdType == eCmdType2)
			{
				goto IL_0062;
			}
		}
		else
		{
			num = 1;
		}
		keyBindCtrl.UpdateCmdType(eCmdType2);
		goto IL_0062;
		IL_0062:
		if (num != 0 || displayedDescription != data.desc)
		{
			SetInteractionDescription(data.desc);
		}
		if (num != 0 || displayedPrefix != data.DescPre)
		{
			bool flag = !string.IsNullOrEmpty(data.DescPre);
			mDesPreTxt.SetActive(flag);
			if (flag)
			{
				mDesPreTxt.SetText(data.DescPre);
			}
			displayedPrefix = data.DescPre;
		}
		visualFrame = Time.frameCount;
		downResp = !data.useHold;
		needHoldCheck = data.needHoldCheck;
		needHoldTime = data.holdCheckTime;
		haveDown = false;
		holdTriggered = false;
		imageProgress.fillAmount = 0f;
		mProgressRoot.SetActive(value: false);
	}

	internal void SetInteractionDescription(string description)
	{
		displayedDescription = description;
		SetName(description);
	}

	private async UniTask ReSizeProgressWidth()
	{
		await UniTask.NextFrame();
		LayoutRebuilder.ForceRebuildLayoutImmediate(content);
		float preferredWidth = LayoutUtility.GetPreferredWidth(content);
		imageProgress.rectTransform.sizeDelta = new Vector2(preferredWidth, 5f);
	}

	public bool InterectPress(eClickType clickType, float holdTime)
	{
		switch (clickType)
		{
		case eClickType.Down:
			haveDown = true;
			if (clickType == eClickType.Down && downResp)
			{
				imageProgress.fillAmount = 1f;
				return true;
			}
			break;
		case eClickType.Hold:
			if (downResp && !haveDown)
			{
				haveDown = true;
			}
			if (clickType == eClickType.Hold && downResp && needHoldCheck)
			{
				return true;
			}
			break;
		case eClickType.Release:
			if (haveDown)
			{
				mProgressRoot.SetActive(value: false);
				imageProgress.fillAmount = 0f;
				haveDown = false;
				holdTriggered = false;
				return true;
			}
			haveDown = false;
			break;
		}
		return false;
	}
}
