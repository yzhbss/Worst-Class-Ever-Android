using System.Collections.Generic;
using Mirror;

public struct RoomRuleSettings_S2C : NetworkMessage
{
	public bool NotifyRulesChanged;

	public bool IsCustomRules;

	public List<RoomRuleValue> RuleValues;

	public string NetworkModManifest { get; set; }
}
