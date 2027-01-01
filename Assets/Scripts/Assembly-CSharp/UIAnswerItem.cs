using UnityEngine;
using UnityEngine.UI;

public class UIAnswerItem : UILableCtrl
{
	[HideInInspector]
	public bool isTrueAnswer;

	public Image selectedIcon;

	private UIQuestionView _panel;

	private int _index;

	public Text answerDesc;

	public void InitIndex(bool isAnswer, int index, UIQuestionView parent, string desc)
	{
		isTrueAnswer = isAnswer;
		_index = index;
		_panel = parent;
		answerDesc.SetTextKey(desc);
	}

	public void SetSelectedState(bool isSelected)
	{
		selectedIcon.SafeSetActive(isSelected);
	}

	public void OnClickSelect()
	{
		if (MonoSingletonT<UnitManager>.Instance.localPlayer.IsStudent)
		{
			_panel.SelectAnswer(_index);
		}
	}
}
