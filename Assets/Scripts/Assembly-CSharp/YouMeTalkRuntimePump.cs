using UnityEngine;

internal sealed class YouMeTalkRuntimePump : MonoBehaviour
{
	private void Update()
	{
		YouMeTalkRuntimeBridge.Update();
	}
}
