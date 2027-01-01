using Mirror;
using UnityEngine;

public static class AudioMessageSerialization
{
	[WeaverPriority]
	public static void WritePlaySoundRequest(this NetworkWriter writer, PlaySoundRequest message)
	{
		writer.WriteVarInt((int)message.PlaySoundType);
		writer.WriteVarUInt((uint)message.AudioName);
		if (RequiresPosition(message.PlaySoundType))
		{
			writer.WriteFloat(message.Position.x);
			writer.WriteFloat(message.Position.y);
			writer.WriteFloat(message.Position.z);
		}
		writer.WriteVarULong(message.UserUID);
		writer.WriteBool(message.IsTrickVoice);
	}

	[WeaverPriority]
	public static PlaySoundRequest ReadPlaySoundRequest(this NetworkReader reader)
	{
		PlaySoundRequest result = new PlaySoundRequest
		{
			PlaySoundType = (EPlaySoundType)reader.ReadVarInt(),
			AudioName = (AudioEvents)reader.ReadVarUInt()
		};
		if (RequiresPosition(result.PlaySoundType))
		{
			result.Position = new Vector3(reader.ReadFloat(), reader.ReadFloat(), reader.ReadFloat());
		}
		result.UserUID = reader.ReadVarULong();
		result.IsTrickVoice = reader.ReadBool();
		return result;
	}

	[WeaverPriority]
	public static void WritePlaySoundResponse(this NetworkWriter writer, PlaySoundResponse message)
	{
		writer.WriteVarInt((int)message.PlaySoundType);
		writer.WriteVarUInt((uint)message.AudioName);
		if (RequiresPosition(message.PlaySoundType))
		{
			writer.WriteFloat(message.Position.x);
			writer.WriteFloat(message.Position.y);
			writer.WriteFloat(message.Position.z);
		}
		writer.WriteVarULong(message.UserUID);
		writer.WriteBool(message.IsTrickVoice);
	}

	[WeaverPriority]
	public static PlaySoundResponse ReadPlaySoundResponse(this NetworkReader reader)
	{
		PlaySoundResponse result = new PlaySoundResponse
		{
			PlaySoundType = (EPlaySoundType)reader.ReadVarInt(),
			AudioName = (AudioEvents)reader.ReadVarUInt()
		};
		if (RequiresPosition(result.PlaySoundType))
		{
			result.Position = new Vector3(reader.ReadFloat(), reader.ReadFloat(), reader.ReadFloat());
		}
		result.UserUID = reader.ReadVarULong();
		result.IsTrickVoice = reader.ReadBool();
		return result;
	}

	private static bool RequiresPosition(EPlaySoundType playSoundType)
	{
		if (playSoundType != EPlaySoundType.Position && playSoundType != EPlaySoundType.UID && playSoundType != EPlaySoundType.OneShoot)
		{
			return playSoundType == EPlaySoundType.RepeatPosition;
		}
		return true;
	}
}
