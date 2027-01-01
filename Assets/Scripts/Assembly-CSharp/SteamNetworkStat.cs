internal enum SteamNetworkStat
{
	HostSuccess = 0,
	HostFailed = 1,
	HostTimeout = 2,
	HostOtherFailed = 3,
	HostEdgegapCapacity = 4,
	HostUosAllocationFailed = 5,
	HostUosServiceUnreachable = 6,
	JoinSuccess = 7,
	JoinFailed = 8,
	JoinRejected = 9,
	JoinTimeout = 10,
	JoinOtherFailed = 11,
	JoinHostReplyTimeout = 12,
	JoinAuthFailed = 13,
	DropNormalEnd = 14,
	DropUnexpected = 15,
	DropTimeout = 16,
	DropConnectionError = 17,
	DropUnknown = 18,
	DropEdgegapRelayTimeout = 19
}
