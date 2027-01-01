using Mirror;

public struct StudentGameStateRequest_C2S : NetworkMessage
{
	public ulong playerUID;

	public bool isPlayingGame;
}
