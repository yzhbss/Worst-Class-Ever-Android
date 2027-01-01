using System.Collections.Generic;
using Mirror;
using UnityEngine;
using UnityEngine.UI;
using cfg;

public class UIQuestionView : UIWindow
{
	public List<UIAnswerItem> answerItems = new List<UIAnswerItem>();

	public Question currentQuestion;

	public ulong answerer;

	private int _currentSelectIndex = -1;

	private readonly GeneratedNavigation mNavigation = new GeneratedNavigation();

	private bool mFinished;

	public Button confirmBtn;

	[SerializeField]
	private Text confirmLabel;

	public Text questionDesc;

	private bool CanAnswer
	{
		get
		{
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			if (localPlayer != null && localPlayer.IsStudent)
			{
				return MonoSingletonT<UnitManager>.Instance.localPlayerUID == answerer;
			}
			return false;
		}
	}

	protected override void Initialize()
	{
		base.Initialize();
		base.m_WindowType = EUIWindowType.Question;
		base.m_CanvasOrder = ECanvasOrderType.Menu;
	}

	protected override void OnActive(IUIParam param)
	{
		base.OnActive(param);
		mFinished = false;
		if (param is UIQuestionData uIQuestionData)
		{
			InitQuestion(uIQuestionData.questionID, uIQuestionData.answererUID);
		}
		confirmBtn.AddCallback(OnClickSubmit);
		MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<InputComponent>()?.ForceStopMove();
	}

	protected override void OnPassive()
	{
		base.OnPassive();
		confirmBtn.RemoveCallback(OnClickSubmit);
	}

	protected override void OnRecycle()
	{
		base.OnRecycle();
	}

	public void InitQuestion(int questionID, ulong answerer)
	{
		this.answerer = answerer;
		_currentSelectIndex = -1;
		currentQuestion = Tables.TbQuestion.GetOrDefault(questionID);
		SetAnswerIndex();
		confirmLabel.SetTextKey((CanAnswer && currentQuestion != null) ? "UI_Question_p_Submit" : "UI_Setting_p_Back");
		if (currentQuestion == null)
		{
			questionDesc.SetTextKey(null);
			Debug.LogError($"问答配置错误{questionID}");
		}
		else
		{
			questionDesc.SetTextKey(currentQuestion.Describe);
		}
	}

	public void SetAnswerIndex()
	{
		List<Button> list = new List<Button>(answerItems.Count);
		for (int i = 0; i < answerItems.Count; i++)
		{
			UIAnswerItem uIAnswerItem = answerItems[i];
			bool flag = currentQuestion != null && i < currentQuestion.Answer.Count;
			uIAnswerItem.gameObject.SetActive(flag);
			if (flag)
			{
				uIAnswerItem.InitIndex(i == currentQuestion.TrueAnswer, i, this, currentQuestion.Answer[i]);
				uIAnswerItem.SetSelectedState(i == _currentSelectIndex);
				Button component = uIAnswerItem.GetComponent<Button>();
				component.interactable = CanAnswer;
				if (component.interactable)
				{
					list.Add(component);
				}
			}
		}
		list.Add(confirmBtn);
		for (int j = 0; j < list.Count; j++)
		{
			mNavigation.Set(list[j], (j > 0) ? list[j - 1] : null, (j + 1 < list.Count) ? list[j + 1] : null);
		}
	}

	public void SelectAnswer(int index)
	{
		if (_currentSelectIndex == index)
		{
			_currentSelectIndex = -1;
		}
		else
		{
			_currentSelectIndex = index;
		}
		RefreshAnswerState();
	}

	public void RefreshAnswerState()
	{
		for (int i = 0; i < answerItems.Count; i++)
		{
			answerItems[i].SetSelectedState(i == _currentSelectIndex);
		}
	}

	public override void UIBack()
	{
		FinishQuestion(-1);
	}

	public void OnClickSubmit()
	{
		FinishQuestion(_currentSelectIndex);
	}

	private void FinishQuestion(int answer)
	{
		if (mFinished)
		{
			return;
		}
		mFinished = true;
		bool canAnswer = CanAnswer;
		CloseWindow();
		if (canAnswer)
		{
			AnswerQuestionMessageRequest_C2S answerQuestionMessageRequest_C2S = new AnswerQuestionMessageRequest_C2S
			{
				chooseAnswer = answer
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
				MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().OnAnswerQuestionMessageRequest(connectByPlayerUID, answerQuestionMessageRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(answerQuestionMessageRequest_C2S);
			}
		}
	}

	public void ResponseShowAnswer(int chooseAnswer)
	{
		if (!mFinished)
		{
			mFinished = true;
			if (currentQuestion == null)
			{
				CloseWindow();
				return;
			}
			Debug.LogError("学生选择了" + chooseAnswer switch
			{
				0 => "A", 
				1 => "B", 
				2 => "C", 
				3 => "D", 
				_ => "None", 
			} + "。正确答案" + currentQuestion.TrueAnswer switch
			{
				0 => "A", 
				1 => "B", 
				2 => "C", 
				3 => "D", 
				_ => "None", 
			});
			CloseWindow();
		}
	}
}
