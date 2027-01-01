using System.Collections.Generic;

public interface IVoiceActivitySource
{
	void CollectVoiceActivity(List<VoiceActivity> activities);
}
