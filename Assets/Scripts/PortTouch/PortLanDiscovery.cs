using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Mirror;
using Unity.Sync.Relay.Lobby;
using UnityEngine;

/// <summary>
/// 局域网房间发现：房主通过 UDP 广播房间信息，客户端监听并生成房间列表。
/// 原版 Local 模式只能手输 IP，没有大厅；这里补一个轻量广播发现，让房间列表只显示局域网房间。
/// </summary>
public class PortLanDiscovery : MonoBehaviour
{
    public const int DiscoveryPort = 47777;

    // WCELAN2：广播附带客户端版本号与「游戏中」状态；旧版 WCELAN1 客户端无法解析，天然隔离
    private const string Magic = "WCELAN2";
    private const float BeaconInterval = 0.8f;
    private const float RoomTtlSeconds = 4.5f;

    private class LanRoom
    {
        public string Ip;
        public string Name;
        public int Players;
        public int MaxPlayers;
        public bool InGame;
        public DateTime LastSeenUtc;
    }

    private static PortLanDiscovery s_Instance;
    private static readonly object s_Lock = new object();
    private static readonly Dictionary<string, LanRoom> s_Rooms = new Dictionary<string, LanRoom>();

    private static volatile bool s_HostActive;
    private static volatile bool s_HostInGame;
    private static string s_HostName = "";
    private static int s_HostPlayers = 1;
    private static int s_HostMaxPlayers = 8;

    /// <summary>由 NetManager.SetRoomStarted 调用，标记本房是否已进入游戏（房间列表显示「游戏中」）。</summary>
    public static void SetHostInGame(bool inGame)
    {
        s_HostInGame = inGame;
    }

    private static Thread s_BeaconThread;
    private static Thread s_ListenThread;
    private static readonly object s_BeaconLock = new object();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoEnsure()
    {
        if (Application.isMobilePlatform) EnsureCreated();
    }

    public static void EnsureCreated()
    {
        if (s_Instance != null) return;
        var go = new GameObject("PortLanDiscovery");
        DontDestroyOnLoad(go);
        s_Instance = go.AddComponent<PortLanDiscovery>();
        EnsureListenThread();
    }

    private void Update()
    {
        bool localMode = GameRoot.Inst != null && GameRoot.Inst.NetworkType == ENetworkType.Local;
        // 游戏中场景也要继续广播，这样房间列表才会显示「游戏中」标志而不是让房间消失
        bool hosting = localMode
            && NetworkServer.active
            && NetworkServer.localConnection != null
            && MonoSingletonT<RoomManager>.IsSingletonActive();

        if (!hosting)
        {
            s_HostActive = false;
            return;
        }

        string roomName = "";
        if (MonoSingletonT<NetManager>.IsSingletonActive() && MonoSingletonT<NetManager>.Instance.RoomName != null)
            roomName = MonoSingletonT<NetManager>.Instance.RoomName;

        var rm = MonoSingletonT<RoomManager>.Instance;
        int players = (rm.CurrentRoom != null) ? Mathf.Max(1, rm.CurrentRoom.PlayerCount) : Mathf.Max(1, s_HostPlayers);
        int maxPlayers = Mathf.Max(1, rm.PlayerLimit);
        if (maxPlayers <= 1) maxPlayers = Mathf.Max(1, s_HostMaxPlayers);

        lock (s_BeaconLock)
        {
            s_HostName = roomName;
            s_HostPlayers = players;
            s_HostMaxPlayers = maxPlayers;
        }
        EnsureBeaconThread();
        s_HostActive = true;
    }

    // ------------------------------------------------------------------ 房主广播

    private static void EnsureBeaconThread()
    {
        if (s_BeaconThread != null && s_BeaconThread.IsAlive) return;
        s_BeaconThread = new Thread(BeaconLoop)
        {
            IsBackground = true,
            Name = "PortLanBeacon"
        };
        s_BeaconThread.Start();
    }

    private static void BeaconLoop()
    {
        UdpClient udp = null;
        DateTime nextSend = DateTime.MinValue;
        DateTime nextDirectedRefresh = DateTime.MinValue;
        List<IPAddress> directed = new List<IPAddress>();

        while (true)
        {
            try
            {
                Thread.Sleep(100);
                if (!s_HostActive) continue;

                DateTime now = DateTime.UtcNow;
                if (now >= nextDirectedRefresh)
                {
                    nextDirectedRefresh = now.AddSeconds(10);
                    directed = GetBroadcastAddresses();
                }
                if (now < nextSend) continue;

                string name;
                int players, maxPlayers;
                bool inGame;
                lock (s_BeaconLock)
                {
                    name = s_HostName ?? "";
                    players = s_HostPlayers;
                    maxPlayers = s_HostMaxPlayers;
                    inGame = s_HostInGame;
                }
                string payload = Magic + "|" + PortVersion.VersionIndex + "|" + (inGame ? "1" : "0")
                    + "|" + Convert.ToBase64String(Encoding.UTF8.GetBytes(name))
                    + "|" + players + "|" + maxPlayers;
                byte[] data = Encoding.UTF8.GetBytes(payload);

                if (udp == null)
                {
                    udp = new UdpClient(AddressFamily.InterNetwork);
                    udp.Client.EnableBroadcast = true;
                }

                try { udp.Send(data, data.Length, new IPEndPoint(IPAddress.Broadcast, DiscoveryPort)); }
                catch { }
                for (int i = 0; i < directed.Count; i++)
                {
                    try { udp.Send(data, data.Length, new IPEndPoint(directed[i], DiscoveryPort)); }
                    catch { }
                }
                nextSend = DateTime.UtcNow.AddSeconds(BeaconInterval);
            }
            catch
            {
                try { if (udp != null) udp.Close(); } catch { }
                udp = null;
                nextSend = DateTime.UtcNow.AddSeconds(1);
            }
        }
    }

    /// <summary>按本机 IPv4 推算 /24 定向广播地址（有些路由器会丢弃 255.255.255.255）。</summary>
    private static List<IPAddress> GetBroadcastAddresses()
    {
        var result = new List<IPAddress>();
        try
        {
            string local = GameUtility.GetLocalIPv4();
            IPAddress ip;
            if (IPAddress.TryParse(local, out ip) && ip.AddressFamily == AddressFamily.InterNetwork)
            {
                byte[] b = ip.GetAddressBytes();
                if (b.Length == 4 && b[0] != 127)
                {
                    result.Add(new IPAddress(new byte[] { b[0], b[1], b[2], 255 }));
                }
            }
        }
        catch { }
        return result;
    }

    // ------------------------------------------------------------------ 客户端监听

    private static void EnsureListenThread()
    {
        if (s_ListenThread != null && s_ListenThread.IsAlive) return;
        s_ListenThread = new Thread(ListenLoop)
        {
            IsBackground = true,
            Name = "PortLanListen"
        };
        s_ListenThread.Start();
    }

    private static void ListenLoop()
    {
        while (true)
        {
            UdpClient udp = null;
            try
            {
                udp = new UdpClient();
                udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                udp.Client.Bind(new IPEndPoint(IPAddress.Any, DiscoveryPort));
                udp.Client.ReceiveTimeout = 1000;
                while (true)
                {
                    IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                    byte[] data;
                    try
                    {
                        data = udp.Receive(ref ep);
                    }
                    catch (SocketException)
                    {
                        continue;   // 接收超时，继续等
                    }
                    HandlePacket(data, ep.Address);
                }
            }
            catch
            {
                Thread.Sleep(2000);
            }
            finally
            {
                try { if (udp != null) udp.Close(); } catch { }
            }
        }
    }

    private static void HandlePacket(byte[] data, IPAddress sender)
    {
        if (data == null || sender == null) return;
        if (NetworkServer.active) return;   // 自己当前是房主，不需要把自己列进房间列表
        try
        {
            string text = Encoding.UTF8.GetString(data);
            string[] parts = text.Split('|');
            // WCELAN2|版本|游戏中|Base64房间名|人数|上限；拒绝旧版与版本号不匹配的广播
            if (parts.Length < 6 || parts[0] != Magic) return;
            int version;
            if (!int.TryParse(parts[1], out version) || version != PortVersion.VersionIndex) return;
            bool inGame = parts[2] == "1";
            string name = Encoding.UTF8.GetString(Convert.FromBase64String(parts[3]));
            int players, maxPlayers;
            if (!int.TryParse(parts[4], out players)) players = 1;
            if (!int.TryParse(parts[5], out maxPlayers)) maxPlayers = 8;
            if (players < 0) players = 0;
            if (maxPlayers <= 0) maxPlayers = 8;
            string ip = sender.ToString();
            if (ip == "127.0.0.1" || ip == "::1") return;
            lock (s_Lock)
            {
                s_Rooms[ip] = new LanRoom
                {
                    Ip = ip,
                    Name = string.IsNullOrWhiteSpace(name) ? ip : name,
                    Players = players,
                    MaxPlayers = maxPlayers,
                    InGame = inGame,
                    LastSeenUtc = DateTime.UtcNow
                };
            }
        }
        catch { }
    }

    // ------------------------------------------------------------------ 房间列表

    public static List<LobbyRoom> BuildRoomList()
    {
        var list = new List<LobbyRoom>();
        DateTime now = DateTime.UtcNow;
        lock (s_Lock)
        {
            List<string> dead = null;
            foreach (KeyValuePair<string, LanRoom> kv in s_Rooms)
            {
                LanRoom r = kv.Value;
                if ((now - r.LastSeenUtc).TotalSeconds > RoomTtlSeconds)
                {
                    if (dead == null) dead = new List<string>();
                    dead.Add(kv.Key);
                    continue;
                }
                list.Add(ToLobbyRoom(r));
            }
            if (dead != null)
            {
                for (int i = 0; i < dead.Count; i++) s_Rooms.Remove(dead[i]);
            }
        }
        return list;
    }

    private static LobbyRoom ToLobbyRoom(LanRoom r)
    {
        int players = Mathf.Clamp(r.Players, 0, 8);
        int maxPlayers = Mathf.Clamp(r.MaxPlayers, 1, 8);
        var props = new Dictionary<string, string>
        {
            { UOSRoomUtility.RoomNameProperty, r.Name },
            { UOSRoomUtility.PlayerLimitProperty, maxPlayers.ToString() },
            { UOSRoomUtility.NetworkProviderProperty, "local" }
        };
        return new LobbyRoom
        {
            RoomUuid = r.Ip,
            RoomCode = r.Ip,
            Name = r.Name,
            JoinCode = "LC_" + r.Ip,
            Status = r.InGame ? LobbyRoomStatus.Running : LobbyRoomStatus.Ready,
            Visibility = LobbyRoomVisibility.Public,
            PlayerCount = (uint)players,
            MaxPlayers = (uint)maxPlayers,
            CustomProperties = props
        };
    }
}
