using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using YouMe;

public class YouMeSurveyPanel : MonoBehaviour
{
	private class OptionRow
	{
		public int optionId;

		public Toggle toggle;

		public Text indexText;

		public Text optionText;
	}

	private class QuestionUI
	{
		public int id;

		public string type;

		public bool required;

		public Text requiredMark;

		public Text indexText;

		public Text questionText;

		public List<OptionRow> options = new List<OptionRow>();

		public InputField input;
	}

	[Header("Header")]
	public Text _txtTitle;

	public Button _btnClose;

	[Header("Content")]
	public GameObject _scrollView;

	public ScrollRect _scrollRect;

	public RectTransform _scrollContent;

	public Text _txtStatus;

	[Header("Loading")]
	public GameObject _loadingMask;

	public RectTransform _loadingSpinner;

	[Header("Footer")]
	public Button _btnSubmit;

	public Text _txtSubmitLabel;

	public Text _txtRequiredHint;

	public Toggle _toggleUploadLog;

	public Text _txtUploadLogLabel;

	[Header("Templates(在 prefab 中为隐藏模板，运行时克隆)")]
	public GameObject _templateQuestionTitle;

	public GameObject _templateOption;

	public GameObject _templateTextInput;

	public Action<string> onSubmit;

	public Action onClosed;

	public Action onCloseClicked;

	public Action<string> onLoadFailed;

	private ulong _submitTaskId;

	private string _submitUserId = "";

	private readonly List<QuestionUI> _questions = new List<QuestionUI>();

	private readonly List<GameObject> _spawned = new List<GameObject>();

	private string _requiredHint = "请先回答带 * 的必答题";

	private bool _inited;

	private const string kColorRed = "#E4393C";

	public void Init()
	{
		if (!_inited)
		{
			_inited = true;
			_btnClose.onClick.AddListener(OnClickClose);
			_btnSubmit.onClick.AddListener(OnClickSubmit);
		}
	}

	public void SetSubmitContext(ulong taskId, string userid)
	{
		_submitTaskId = taskId;
		_submitUserId = ((userid != null) ? userid : "");
	}

	public bool IsUploadLogOn()
	{
		if (_toggleUploadLog != null)
		{
			return _toggleUploadLog.isOn;
		}
		return false;
	}

	private void OnClickClose()
	{
		if (onCloseClicked != null)
		{
			onCloseClicked();
		}
		ClosePanel();
	}

	private void NotifyLoadFailed(string reason)
	{
		if (onLoadFailed != null)
		{
			onLoadFailed(reason);
		}
	}

	private void Awake()
	{
		Init();
	}

	private void Update()
	{
		if (_loadingSpinner != null && _loadingMask != null && _loadingMask.activeSelf)
		{
			_loadingSpinner.Rotate(0f, 0f, -270f * Time.unscaledDeltaTime);
		}
	}

	public void ShowLoading()
	{
		ClearQuestions();
		_txtTitle.text = "";
		_txtStatus.gameObject.SetActive(value: false);
		SetLoadingMaskVisible(visible: true);
		_scrollView.SetActive(value: false);
		_btnSubmit.gameObject.SetActive(value: false);
		_txtRequiredHint.gameObject.SetActive(value: false);
		if (_toggleUploadLog != null)
		{
			_toggleUploadLog.gameObject.SetActive(value: false);
		}
	}

	public void ShowError(string message)
	{
		ClearQuestions();
		SetLoadingMaskVisible(visible: false);
		SetStatusText(message, isError: true);
		_scrollView.SetActive(value: false);
		_btnSubmit.gameObject.SetActive(value: false);
		_txtRequiredHint.gameObject.SetActive(value: false);
		if (_toggleUploadLog != null)
		{
			_toggleUploadLog.gameObject.SetActive(value: false);
		}
	}

	public bool IsLoadingMaskVisible()
	{
		if (_loadingMask != null)
		{
			return _loadingMask.activeSelf;
		}
		return false;
	}

	private void SetLoadingMaskVisible(bool visible)
	{
		if (!(_loadingMask == null))
		{
			_loadingMask.SetActive(visible);
			if (visible && _loadingSpinner != null)
			{
				_loadingSpinner.localRotation = Quaternion.identity;
			}
		}
	}

	public void ApplyResultJson(string strResult)
	{
		JsonData jsonData;
		try
		{
			jsonData = JsonMapper.ToObject(strResult);
		}
		catch (Exception ex)
		{
			Debug.LogError("[Survey] 问卷数据解析失败: " + ex.Message + " raw:" + strResult);
			ShowError("问卷数据解析失败");
			NotifyLoadFailed("parse_failed:" + ex.Message);
			return;
		}
		if (jsonData == null || !jsonData.IsObject)
		{
			ShowError("问卷数据格式错误");
			NotifyLoadFailed("invalid_format");
			return;
		}
		if (HasKey(jsonData, "ErrorCode"))
		{
			int num = JInt(jsonData, "ErrorCode", 0);
			if (num != 0)
			{
				string text = JStr(jsonData, "ErrorInfo", "");
				ShowError("服务器错误(" + num + ")" + (string.IsNullOrEmpty(text) ? "" : (": " + text)));
				NotifyLoadFailed("server_error:" + num + (string.IsNullOrEmpty(text) ? "" : (":" + text)));
				return;
			}
		}
		string text2 = JStr(jsonData, "task_status", "valid");
		if (!"valid".Equals(text2))
		{
			ShowError(GetTaskStatusDesc(text2));
			NotifyLoadFailed("task_status:" + text2);
			return;
		}
		JsonData jsonData2 = null;
		if (HasKey(jsonData, "questionnaire"))
		{
			jsonData2 = jsonData["questionnaire"];
		}
		else if (HasKey(jsonData, "data") && jsonData["data"] != null && jsonData["data"].IsObject && HasKey(jsonData["data"], "questionnaire"))
		{
			jsonData2 = jsonData["data"]["questionnaire"];
		}
		if (jsonData2 == null || !jsonData2.IsObject)
		{
			ShowError("问卷数据缺少 questionnaire 字段");
			NotifyLoadFailed("no_questionnaire");
			return;
		}
		try
		{
			BuildQuestionnaire(jsonData2);
		}
		catch (Exception ex2)
		{
			Debug.LogError("[Survey] 生成问卷界面失败: " + ex2);
			ShowError("生成问卷界面失败");
			NotifyLoadFailed("build_failed:" + ex2.Message);
		}
	}

	private static string GetTaskStatusDesc(string taskStatus)
	{
		return taskStatus switch
		{
			"canceled" => "该问卷已取消", 
			"expired" => "该问卷已过期", 
			"not_started" => "该问卷还未开始", 
			_ => "问卷不可用(" + taskStatus + ")", 
		};
	}

	private void BuildQuestionnaire(JsonData qn)
	{
		ClearQuestions();
		_requiredHint = JStr(qn, "required_hint", "请先回答带 * 的必答题");
		_txtTitle.text = JStr(qn, "title", "问卷调查");
		_txtSubmitLabel.text = JStr(qn, "submit_btn_text", "提交");
		if (_txtUploadLogLabel != null)
		{
			_txtUploadLogLabel.text = JStr(qn, "upload_log_text", "同时上传SDK日志");
		}
		List<KeyValuePair<int, JsonData>> list = new List<KeyValuePair<int, JsonData>>();
		if (HasKey(qn, "questions") && qn["questions"].IsArray)
		{
			for (int i = 0; i < qn["questions"].Count; i++)
			{
				list.Add(new KeyValuePair<int, JsonData>(i, qn["questions"][i]));
			}
		}
		list.Sort((KeyValuePair<int, JsonData> a, KeyValuePair<int, JsonData> b) =>
		{
			int num2 = JInt(a.Value, "seq", 0);
			int num3 = JInt(b.Value, "seq", 0);
			return (num2 != num3) ? num2.CompareTo(num3) : a.Key.CompareTo(b.Key);
		});
		foreach (KeyValuePair<int, JsonData> item in list)
		{
			JsonData value = item.Value;
			string text = JStr(value, "type", "");
			if (text != "multi" && text != "single" && text != "text")
			{
				Debug.LogWarning("[Survey] 跳过不支持的题目类型: " + text);
				continue;
			}
			QuestionUI questionUI = new QuestionUI();
			questionUI.id = JInt(value, "id", 0);
			questionUI.type = text;
			questionUI.required = JBool(value, "required", defaultValue: false);
			int displayIndex = _questions.Count + 1;
			SpawnQuestionTitle(questionUI, displayIndex, JStr(value, "text", ""));
			if (text == "text")
			{
				questionUI.input = SpawnTextInput(JInt(value, "max_len", 0));
			}
			else if (HasKey(value, "options") && value["options"].IsArray)
			{
				for (int num = 0; num < value["options"].Count; num++)
				{
					JsonData data = value["options"][num];
					OptionRow optionRow = SpawnOption(JInt(data, "id", 0), num + 1, JStr(data, "text", ""));
					if (text == "single")
					{
						QuestionUI captureQ = questionUI;
						Toggle captureToggle = optionRow.toggle;
						optionRow.toggle.onValueChanged.AddListener((bool isOn) =>
						{
							if (!isOn)
							{
								return;
							}
							foreach (OptionRow option in captureQ.options)
							{
								if (option.toggle != captureToggle)
								{
									option.toggle.isOn = false;
								}
							}
						});
					}
					questionUI.options.Add(optionRow);
				}
			}
			_questions.Add(questionUI);
		}
		if (_questions.Count == 0)
		{
			ShowError("问卷暂无题目");
			NotifyLoadFailed("no_questions");
			return;
		}
		SetLoadingMaskVisible(visible: false);
		_txtStatus.gameObject.SetActive(value: false);
		_scrollView.SetActive(value: true);
		_btnSubmit.gameObject.SetActive(value: true);
		_txtRequiredHint.gameObject.SetActive(value: false);
		if (_toggleUploadLog != null)
		{
			_toggleUploadLog.gameObject.SetActive(value: true);
			_toggleUploadLog.isOn = true;
		}
		if (_scrollRect != null)
		{
			_scrollRect.verticalNormalizedPosition = 1f;
		}
	}

	private void OnClickSubmit()
	{
		if (!ValidateRequired())
		{
			_txtRequiredHint.text = _requiredHint;
			_txtRequiredHint.gameObject.SetActive(value: true);
			return;
		}
		string obj = BuildSubmitBody();
		if (onSubmit != null)
		{
			onSubmit(obj);
		}
		ClosePanel();
	}

	public bool ValidateRequired()
	{
		foreach (QuestionUI question in _questions)
		{
			if (!question.required)
			{
				continue;
			}
			if (question.type == "text")
			{
				if (question.input == null || string.IsNullOrEmpty(question.input.text.Trim()))
				{
					return false;
				}
				continue;
			}
			bool flag = false;
			foreach (OptionRow option in question.options)
			{
				if (option.toggle.isOn)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				return false;
			}
		}
		return true;
	}

	public string BuildSubmitBody()
	{
		JsonData jsonData = YouMeSurveyDataBuilder.CreateBaseBody(_submitTaskId, _submitUserId);
		JsonData jsonData2 = new JsonData();
		jsonData2.SetJsonType(JsonType.Array);
		foreach (QuestionUI question in _questions)
		{
			JsonData jsonData3 = new JsonData();
			jsonData3["question_id"] = question.id;
			if (question.type == "text")
			{
				jsonData3["text"] = ((question.input != null) ? question.input.text : "");
			}
			else
			{
				JsonData jsonData4 = new JsonData();
				jsonData4.SetJsonType(JsonType.Array);
				foreach (OptionRow option in question.options)
				{
					if (option.toggle.isOn)
					{
						jsonData4.Add(option.optionId);
					}
				}
				jsonData3["option_ids"] = jsonData4;
			}
			jsonData2.Add(jsonData3);
		}
		jsonData["answers"] = jsonData2;
		return jsonData.ToJson();
	}

	public void ClosePanel()
	{
		base.gameObject.SetActive(value: false);
		if (onClosed != null)
		{
			onClosed();
		}
	}

	private void SetStatusText(string message, bool isError)
	{
		_txtStatus.text = message;
		_txtStatus.color = (isError ? HexColor("#E4393C") : new Color(0.4f, 0.4f, 0.4f, 1f));
		_txtStatus.gameObject.SetActive(value: true);
	}

	private void ClearQuestions()
	{
		foreach (GameObject item in _spawned)
		{
			if (item != null)
			{
				if (Application.isPlaying)
				{
					UnityEngine.Object.Destroy(item);
				}
				else
				{
					UnityEngine.Object.DestroyImmediate(item);
				}
			}
		}
		_spawned.Clear();
		_questions.Clear();
	}

	private GameObject SpawnFromTemplate(GameObject template)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(template, _scrollContent);
		gameObject.SetActive(value: true);
		_spawned.Add(gameObject);
		return gameObject;
	}

	private void SpawnQuestionTitle(QuestionUI question, int displayIndex, string questionText)
	{
		GameObject gameObject = SpawnFromTemplate(_templateQuestionTitle);
		question.requiredMark = gameObject.transform.Find("RequiredMark").GetComponent<Text>();
		question.indexText = gameObject.transform.Find("QuestionContent/QuestionIndex").GetComponent<Text>();
		question.questionText = gameObject.transform.Find("QuestionContent/QuestionText").GetComponent<Text>();
		question.requiredMark.text = "*";
		question.requiredMark.gameObject.SetActive(question.required);
		question.indexText.text = displayIndex + ".";
		question.questionText.text = questionText;
	}

	private OptionRow SpawnOption(int optionId, int seqNumber, string optionText)
	{
		GameObject gameObject = SpawnFromTemplate(_templateOption);
		OptionRow optionRow = new OptionRow();
		optionRow.optionId = optionId;
		optionRow.indexText = gameObject.transform.Find("OptionContent/OptionIndex").GetComponent<Text>();
		optionRow.optionText = gameObject.transform.Find("OptionContent/OptionText").GetComponent<Text>();
		optionRow.toggle = gameObject.GetComponent<Toggle>();
		optionRow.indexText.text = seqNumber.ToString();
		optionRow.optionText.text = optionText;
		optionRow.toggle.isOn = false;
		return optionRow;
	}

	private InputField SpawnTextInput(int maxLen)
	{
		InputField component = SpawnFromTemplate(_templateTextInput).GetComponent<InputField>();
		component.text = "";
		component.characterLimit = Mathf.Max(0, maxLen);
		return component;
	}

	private static Color HexColor(string hex)
	{
		if (ColorUtility.TryParseHtmlString(hex, out var color))
		{
			return color;
		}
		return Color.red;
	}

	public int GetQuestionCount()
	{
		return _questions.Count;
	}

	public int GetOptionCount(int questionIndex)
	{
		return _questions[questionIndex].options.Count;
	}

	public string GetQuestionIndexText(int questionIndex)
	{
		Text indexText = _questions[questionIndex].indexText;
		if (!(indexText != null))
		{
			return "";
		}
		return indexText.text;
	}

	public string GetQuestionText(int questionIndex)
	{
		Text questionText = _questions[questionIndex].questionText;
		if (!(questionText != null))
		{
			return "";
		}
		return questionText.text;
	}

	public bool IsQuestionRequiredMarkVisible(int questionIndex)
	{
		Text requiredMark = _questions[questionIndex].requiredMark;
		if (requiredMark != null)
		{
			return requiredMark.gameObject.activeSelf;
		}
		return false;
	}

	public string GetOptionIndexText(int questionIndex, int optionIndex)
	{
		Text indexText = _questions[questionIndex].options[optionIndex].indexText;
		if (!(indexText != null))
		{
			return "";
		}
		return indexText.text;
	}

	public string GetOptionText(int questionIndex, int optionIndex)
	{
		Text optionText = _questions[questionIndex].options[optionIndex].optionText;
		if (!(optionText != null))
		{
			return "";
		}
		return optionText.text;
	}

	public void SetOptionSelected(int questionIndex, int optionIndex, bool selected)
	{
		_questions[questionIndex].options[optionIndex].toggle.isOn = selected;
	}

	public void SetTextAnswer(int questionIndex, string text)
	{
		if (_questions[questionIndex].input != null)
		{
			_questions[questionIndex].input.text = text;
		}
	}

	public string GetStatusText()
	{
		if (!_txtStatus.gameObject.activeSelf)
		{
			return "";
		}
		return _txtStatus.text;
	}

	private static bool HasKey(JsonData data, string key)
	{
		if (data != null && data.IsObject)
		{
			return ((IDictionary)data).Contains((object)key);
		}
		return false;
	}

	private static int JInt(JsonData data, string key, int defaultValue)
	{
		if (!HasKey(data, key))
		{
			return defaultValue;
		}
		JsonData jsonData = data[key];
		try
		{
			if (jsonData.IsInt)
			{
				return (int)jsonData;
			}
			if (jsonData.IsLong)
			{
				return (int)(long)jsonData;
			}
			if (jsonData.IsDouble)
			{
				return (int)(double)jsonData;
			}
			if (jsonData.IsString && int.TryParse((string)jsonData, out var result))
			{
				return result;
			}
		}
		catch (Exception)
		{
		}
		return defaultValue;
	}

	private static string JStr(JsonData data, string key, string defaultValue)
	{
		if (!HasKey(data, key))
		{
			return defaultValue;
		}
		JsonData jsonData = data[key];
		if (jsonData == null)
		{
			return defaultValue;
		}
		if (!jsonData.IsString)
		{
			return jsonData.ToString();
		}
		return (string)jsonData;
	}

	private static bool JBool(JsonData data, string key, bool defaultValue)
	{
		if (!HasKey(data, key))
		{
			return defaultValue;
		}
		JsonData jsonData = data[key];
		try
		{
			if (jsonData.IsBoolean)
			{
				return (bool)jsonData;
			}
			if (jsonData.IsInt)
			{
				return (int)jsonData != 0;
			}
			if (jsonData.IsString)
			{
				return "true".Equals(((string)jsonData).ToLower());
			}
		}
		catch (Exception)
		{
		}
		return defaultValue;
	}
}
