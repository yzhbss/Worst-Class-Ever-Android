internal sealed class UOSRoomAdminCredentials
{
	internal string Token { get; }

	internal long ExpiresAt { get; }

	internal double DeadlineSeconds { get; }

	internal UOSRoomAdminCredentials(string token, long expiresAt, double deadlineSeconds)
	{
		Token = token;
		ExpiresAt = expiresAt;
		DeadlineSeconds = deadlineSeconds;
	}
}
