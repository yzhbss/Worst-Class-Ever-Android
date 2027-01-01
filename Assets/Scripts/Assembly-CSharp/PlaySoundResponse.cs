using Mirror;
using School.Net.Serialization;
using UnityEngine;

[ValidateCustomSyncSerialization(typeof(AudioMessageSerialization), "WritePlaySoundResponse", "ReadPlaySoundResponse")]
public struct PlaySoundResponse : NetworkMessage
{
	public EPlaySoundType PlaySoundType;

	public AudioEvents AudioName;

	public Vector3 Position;

	public ulong UserUID;

	public bool IsTrickVoice;
}
