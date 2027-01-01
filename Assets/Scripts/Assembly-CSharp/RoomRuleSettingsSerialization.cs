using Mirror;

public static class RoomRuleSettingsSerialization
{
	public static void WriteRoomRuleSettings(this NetworkWriter writer, RoomRuleSettings_S2C response)
	{
		writer.WriteBool(response.NotifyRulesChanged);
		writer.WriteBool(response.IsCustomRules);
		writer.WriteList(response.RuleValues);
		if (response.NetworkModManifest != null)
		{
			writer.WriteString(response.NetworkModManifest);
		}
	}

	public static RoomRuleSettings_S2C ReadRoomRuleSettings(this NetworkReader reader)
	{
		return new RoomRuleSettings_S2C
		{
			NotifyRulesChanged = reader.ReadBool(),
			IsCustomRules = reader.ReadBool(),
			RuleValues = reader.ReadList<RoomRuleValue>(),
			NetworkModManifest = ((reader.Remaining > 0) ? reader.ReadString() : null)
		};
	}

	public static void WriteRoomRuleValue(this NetworkWriter writer, RoomRuleValue value)
	{
		writer.WriteVarInt((int)value.Category);
		writer.WriteVarInt((int)value.RuleId);
		writer.WriteVarInt(value.ItemID);
		writer.WriteString(value.Value);
	}

	public static RoomRuleValue ReadRoomRuleValue(this NetworkReader reader)
	{
		return new RoomRuleValue
		{
			Category = (ERoomRuleCategory)reader.ReadVarInt(),
			RuleId = (ERoomRuleId)reader.ReadVarInt(),
			ItemID = reader.ReadVarInt(),
			Value = reader.ReadString()
		};
	}
}
