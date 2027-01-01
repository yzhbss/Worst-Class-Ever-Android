using Mirror;

public static class DrawerStateSerialization
{
	public static void WriteDrawerState(this NetworkWriter writer, DrawerStateMessageResponse_S2C state)
	{
		writer.WriteVarULong(state.unitUID);
		writer.WriteBool(state.openState);
		if (state.rejectedRequestID != 0L)
		{
			writer.WriteVarULong(state.rejectedRequestID);
		}
	}

	public static DrawerStateMessageResponse_S2C ReadDrawerState(this NetworkReader reader)
	{
		return new DrawerStateMessageResponse_S2C
		{
			unitUID = reader.ReadVarULong(),
			openState = reader.ReadBool(),
			rejectedRequestID = ((reader.Remaining > 0) ? reader.ReadVarULong() : 0)
		};
	}
}
