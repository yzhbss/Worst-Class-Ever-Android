namespace YouMe
{
	public delegate void UnityAIAgentResultCallbackDelegate(string aiRoom, string aiName, YouMeAIAgentResultType type, ulong roundMs, bool isFinal, string result);
}
