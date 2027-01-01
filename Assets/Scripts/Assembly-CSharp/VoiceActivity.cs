public readonly struct VoiceActivity
{
	public readonly string VoiceId;

	public readonly float Level;

	public readonly bool IsLocal;

	public VoiceActivity(string voiceId, float level, bool isLocal = false)
	{
		VoiceId = voiceId;
		Level = level;
		IsLocal = isLocal;
	}
}
