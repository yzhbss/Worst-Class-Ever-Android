using Mirror;

public static class BookStateChangeSerialization
{
	public static void WriteBookStateChange(this NetworkWriter writer, BookStateChangeMessageResponse_S2C message)
	{
		writer.WriteVarULong(message.bookUID);
		writer.WriteBool(message.turnPage);
		writer.WriteByte((byte)message.subject);
		writer.WriteVarInt(message.page);
		writer.WriteVarUInt(message.requestID);
		writer.WriteVarULong(message.requesterUID);
		if (!message.turnPage)
		{
			writer.WriteVarULong(message.chairUID);
			writer.WriteVarULong(message.holderUID);
			writer.WriteVarInt((int)message.State);
			writer.Write(message.mount);
		}
	}

	public static BookStateChangeMessageResponse_S2C ReadBookStateChange(this NetworkReader reader)
	{
		BookStateChangeMessageResponse_S2C result = new BookStateChangeMessageResponse_S2C
		{
			bookUID = reader.ReadVarULong(),
			turnPage = reader.ReadBool(),
			subject = (EBookSubject)reader.ReadByte(),
			page = reader.ReadVarInt()
		};
		result.requestID = reader.ReadVarUInt();
		result.requesterUID = reader.ReadVarULong();
		if (result.turnPage)
		{
			return result;
		}
		result.chairUID = reader.ReadVarULong();
		result.holderUID = reader.ReadVarULong();
		result.State = (EBookState)reader.ReadVarInt();
		result.mount = reader.Read<MountingPointDataNet>();
		return result;
	}
}
