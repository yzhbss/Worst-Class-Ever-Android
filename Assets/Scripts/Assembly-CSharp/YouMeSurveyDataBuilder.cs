using YouMe;

public static class YouMeSurveyDataBuilder
{
	public const string kCommandQuestions = "survey_questions";

	public const string kCommandSubmit = "survey_submit";

	public const ulong kMockTaskId = 10002uL;

	public const string kMockUserId = "mock_user";

	public const string kMockResultJson = "{\n  \"ActionStatus\": \"OK\",\n  \"ErrorCode\": 0,\n  \"ErrorInfo\": \"\",\n  \"task_status\": \"valid\",\n  \"questionnaire\": {\n    \"qid\": 1, \"version\": 3, \"lang\": \"zh-CN\",\n    \"title\": \"语音体验调查\",\n    \"submit_btn_text\": \"提交\",\n    \"required_hint\": \"请先回答带 * 的必答题\",\n    \"upload_log_text\": \"同时上传SDK日志\",\n    \"questions\": [\n      {\"id\": 101, \"seq\": 1, \"type\": \"single\", \"required\": true,\n       \"text\": \"你对本次语音通话整体是否满意？\",\n       \"options\": [\n         {\"id\": 1001, \"text\": \"满意\"},\n         {\"id\": 1002, \"text\": \"不满意\"}\n       ]},\n      {\"id\": 103, \"seq\": 2, \"type\": \"multi\", \"required\": true,\n       \"text\": \"你遇到过哪些问题？（可多选）\",\n       \"options\": [\n         {\"id\": 1003, \"text\": \"杂音/回声\"},\n         {\"id\": 1004, \"text\": \"断续/卡顿\"},\n         {\"id\": 1005, \"text\": \"延迟高\"},\n         {\"id\": 1006, \"text\": \"音量小\"},\n         {\"id\": 1007, \"text\": \"没有遇到问题\"}\n       ]},\n      {\"id\": 102, \"seq\": 3, \"type\": \"text\", \"required\": false,\n       \"text\": \"其他建议\", \"max_len\": 200}\n    ]\n  }\n}";

	public static JsonData CreateBaseBody(ulong taskId, string userid)
	{
		return new JsonData
		{
			["task_id"] = (long)taskId,
			["userid"] = ((userid != null) ? userid : "")
		};
	}

	public static string BuildQuestionsBody(ulong taskId, string userid)
	{
		return BuildQuestionsBody(taskId, userid, "");
	}

	public static string BuildQuestionsBody(ulong taskId, string userid, string lang)
	{
		JsonData jsonData = CreateBaseBody(taskId, userid);
		jsonData["lang"] = ((lang != null) ? lang : "");
		return jsonData.ToJson();
	}
}
