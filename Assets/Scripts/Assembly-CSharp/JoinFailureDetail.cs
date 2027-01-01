internal enum JoinFailureDetail
{
	Unknown = 0,
	RoomFull = 1,
	RoomNotFound = 2,
	RoomClosed = 3,
	RoomUnavailable = 4,
	InvalidCode = 5,
	VersionMismatch = 6,
	AuthFailed = 7,
	AccessDenied = 8,
	SessionConflict = 9,
	RateLimited = 10,
	Timeout = 11,
	ConnectionFailed = 12,
	ServiceError = 13,
	ClientStateFailed = 14,
	UnmappedCode = 15,
	AdmissionFailed = 16
}
