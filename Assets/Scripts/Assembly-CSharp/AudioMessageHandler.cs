using Mirror;

[NetMessageHandler(ENetMessageHandlerType.Audio)]
public class AudioMessageHandler : INetMessageHandler
{
	private static bool IsLocalServer => NetworkServer.active;

	public void RegisterClientMessageHandlers()
	{
		NetworkClient.RegisterHandler<PlaySoundResponse>(OnPlaySoundResponse);
	}

	public void UnRegisterClientMessageHandlers()
	{
		NetworkClient.UnregisterHandler<PlaySoundResponse>();
	}

	private void OnPlaySoundResponse(PlaySoundResponse response)
	{
		if (!IsLocalServer)
		{
			PlayReceivedSound(response);
		}
	}

	private void PlayReceivedSound(PlaySoundResponse response)
	{
		if (response.PlaySoundType == EPlaySoundType.None || !AudioEventsMap.TryGetResource(response.AudioName, out var _))
		{
			return;
		}
		TrickVoiceSenseComponent.NotifySound(response);
		PlaySoundRequest request = new PlaySoundRequest
		{
			PlaySoundType = EPlaySoundType.None,
			AudioName = response.AudioName,
			Position = response.Position,
			UserUID = response.UserUID,
			IsTrickVoice = response.IsTrickVoice
		};
		switch (response.PlaySoundType)
		{
		case EPlaySoundType.Global:
			MonoSingletonT<AudioManager>.Instance.PlayGlobal(response.AudioName, request);
			break;
		case EPlaySoundType.Position:
			MonoSingletonT<AudioManager>.Instance.Play(response.AudioName, response.Position, request, isCache: true);
			break;
		case EPlaySoundType.RepeatPosition:
			MonoSingletonT<AudioManager>.Instance.PlayRepeatingAtPosition(response.AudioName, response.Position, request);
			break;
		case EPlaySoundType.UID:
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.UserUID);
			if (unitByUID?.model != null)
			{
				MonoSingletonT<AudioManager>.Instance.Play(response.AudioName, unitByUID.model.gameObject, request, isCache: true);
			}
			else
			{
				MonoSingletonT<AudioManager>.Instance.Play(response.AudioName, response.Position, request, isCache: true);
			}
			break;
		}
		case EPlaySoundType.OneShoot:
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(response.AudioName, response.Position, request);
			break;
		case EPlaySoundType.Stop:
			MonoSingletonT<AudioManager>.Instance.StopAudio(response.AudioName, response.UserUID);
			break;
		}
	}

	public void RegisterServerMessageHandlers()
	{
		NetworkServer.RegisterHandler<PlaySoundRequest>(OnPlaySoundRequest);
	}

	public void UnRegisterServerMessageHandlers()
	{
		NetworkServer.UnregisterHandler<PlaySoundRequest>();
	}

	private void OnPlaySoundRequest(NetworkConnectionToClient connectionToClient, PlaySoundRequest request)
	{
		if (request.PlaySoundType == EPlaySoundType.None || !AudioEventsMap.TryGetResource(request.AudioName, out var _))
		{
			return;
		}
		PlaySoundResponse playSoundResponse = new PlaySoundResponse
		{
			PlaySoundType = request.PlaySoundType,
			AudioName = request.AudioName,
			Position = request.Position,
			UserUID = request.UserUID,
			IsTrickVoice = request.IsTrickVoice
		};
		if (playSoundResponse.PlaySoundType == EPlaySoundType.UID)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(playSoundResponse.UserUID);
			if (unitByUID?.transform != null)
			{
				playSoundResponse.Position = unitByUID.Position;
			}
		}
		PlayReceivedSound(playSoundResponse);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(playSoundResponse, connectionToClient);
	}
}
