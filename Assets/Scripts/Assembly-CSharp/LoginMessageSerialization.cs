using Mirror;

public static class LoginMessageSerialization
{
	public const uint CurrentUIDProtocolVersion = 3149u;

	public const uint CurrentRoomAuthVersion = 2u;

	public const uint CurrentSteamRoomAuthVersion = 3u;

	public static void WriteSteamRoomInvite(this NetworkWriter writer, SteamRoomInvite_S2C message)
	{
		writer.WriteVarULong(message.LobbyId);
		writer.WriteBool(message.IsPrivate);
		writer.WriteString(message.Secret);
	}

	public static SteamRoomInvite_S2C ReadSteamRoomInvite(this NetworkReader reader)
	{
		return new SteamRoomInvite_S2C
		{
			LobbyId = reader.ReadVarULong(),
			IsPrivate = reader.ReadBool(),
			Secret = reader.ReadString()
		};
	}

	public static void WriteLoginRequest(this NetworkWriter writer, Login_C2S request)
	{
		writer.WriteVarUInt(request.UID);
		writer.WriteString(request.PlayerID);
		writer.WriteVarInt(request.VersionIndex);
		writer.WriteVarUInt(request.UIDProtocolVersion);
		if (request.RoomAuthVersion != 0)
		{
			writer.WriteVarUInt(request.RoomAuthVersion);
			if (request.RoomAuthVersion == 3)
			{
				writer.WriteString(request.SteamInviteSecret);
				writer.WriteVarULong(request.SteamLobbyId);
			}
			else
			{
				writer.WriteString((request.RoomAuthVersion == 2) ? request.ClaimedSteamId : request.SteamTicket);
			}
		}
	}

	public static Login_C2S ReadLoginRequest(this NetworkReader reader)
	{
		Login_C2S result = new Login_C2S
		{
			UID = reader.ReadVarUInt(),
			PlayerID = reader.ReadString(),
			VersionIndex = ((reader.Remaining != 0) ? reader.ReadVarInt() : 0),
			UIDProtocolVersion = ((reader.Remaining != 0) ? reader.ReadVarUInt() : 0u)
		};
		if (reader.Remaining > 0)
		{
			result.RoomAuthVersion = reader.ReadVarUInt();
			string text = reader.ReadString();
			if (result.RoomAuthVersion == 3)
			{
				result.SteamInviteSecret = text;
				result.SteamLobbyId = reader.ReadVarULong();
			}
			else if (result.RoomAuthVersion == 2)
			{
				result.ClaimedSteamId = text;
			}
			else
			{
				result.SteamTicket = text;
			}
		}
		return result;
	}

	public static void WriteLoginResponse(this NetworkWriter writer, Login_S2C response)
	{
		writer.WriteByte((byte)response.ErrorCode);
		writer.WriteVarULong(response.LobbyCode);
		writer.WriteBool(response.isTestScene);
		writer.WriteVarInt(response.HostBuildId);
		writer.WriteString(response.VersionID);
		writer.WriteVarInt(response.VersionIndex);
		writer.WriteVarUInt(response.UIDProtocolVersion);
		if (response.RoomAuthVersion != 0)
		{
			writer.WriteVarUInt(response.RoomAuthVersion);
		}
	}

	public static Login_S2C ReadLoginResponse(this NetworkReader reader)
	{
		Login_S2C result = new Login_S2C
		{
			ErrorCode = (ELoginErrorCode)reader.ReadByte(),
			LobbyCode = reader.ReadVarULong(),
			isTestScene = reader.ReadBool(),
			HostBuildId = reader.ReadVarInt(),
			VersionID = ((reader.Remaining == 0) ? null : reader.ReadString())
		};
		if (reader.Remaining > 0)
		{
			result.VersionIndex = reader.ReadVarInt();
		}
		result.UIDProtocolVersion = ((reader.Remaining != 0) ? reader.ReadVarUInt() : 0u);
		result.RoomAuthVersion = ((reader.Remaining != 0) ? reader.ReadVarUInt() : 0u);
		return result;
	}
}
