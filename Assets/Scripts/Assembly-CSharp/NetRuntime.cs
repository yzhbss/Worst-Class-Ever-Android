using Mirror;

public static class NetRuntime
{
	public const int SERVER_TICK_RATE = 30;

	public static bool HasSession
	{
		get
		{
			if (!NetworkClient.active)
			{
				return NetworkServer.active;
			}
			return true;
		}
	}

	public static bool IsServer => MonoSingletonT<NetManager>.Instance.IsHost();

	public static bool IsClientOnly => MonoSingletonT<NetManager>.Instance.IsClientOnly();

	public static bool IsAuthority
	{
		get
		{
			if (!IsServer)
			{
				return !HasSession;
			}
			return true;
		}
	}

	public static bool IsConnected => HasSession;

	public static NetworkConnection Connection
	{
		get
		{
			if (!NetworkServer.active)
			{
				return NetworkClient.connection;
			}
			return NetworkServer.localConnection;
		}
	}

	public static double SessionTime => NetworkTime.time;

	public static double Rtt => NetworkTime.rtt;

	public static float TickDelta => 1f / 30f;

	internal static void ApplyNetworkTickRate()
	{
		NetworkServer.tickRate = 30;
	}

	public static int GetServerTick()
	{
		return (int)(NetworkTime.time * 30.0);
	}
}
