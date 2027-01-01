using System;
using System.Collections.Generic;

public interface IVoiceBackend : IDisposable
{
	bool IsAvailable { get; }

	string LocalPlayerId { get; }

	string ActiveMicrophoneName { get; }

	event Action StateChanged;

	void Update();

	void GetMicrophoneDevices(List<string> devices);

	void SetMicrophone(string deviceName);

	void SetMicrophoneGain(float gain);

	void SetPlaybackVolume(float volume);

	void SetActivationMode(EVoiceActivationMode mode);

	void SetPushToTalk(bool pressed);

	void ResetMicrophoneCapture();

	void ApplyRoomMutes(IReadOnlyCollection<string> voiceIds);

	void ClearRoomMutes();
}
