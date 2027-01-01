using Mirror;
using School.Net.Serialization;
using UnityEngine;

[ValidateCustomSyncSerialization(typeof(AudioMessageSerialization), "WritePlaySoundRequest", "ReadPlaySoundRequest")]
public struct PlaySoundRequest : NetworkMessage
{
	public EPlaySoundType PlaySoundType;

	public AudioEvents AudioName;

	public Vector3 Position;

	public ulong UserUID;

	public bool IsTrickVoice;
}
