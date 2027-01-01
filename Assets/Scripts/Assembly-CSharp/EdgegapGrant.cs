using System;

public sealed class EdgegapGrant
{
	public string RoomId { get; private set; }

	public string Generation { get; private set; }

	public string AdmissionId { get; private set; }

	public string Role { get; private set; }

	public string SteamId { get; private set; }

	public string RelayAddress { get; private set; }

	public ushort RelayPort { get; private set; }

	public uint SessionAuthorizationToken { get; private set; }

	public uint UserAuthorizationToken { get; private set; }

	public long ExpiresAt { get; private set; }

	public string AdmissionProof { get; private set; }

	public string RoomDescriptor { get; private set; }

	public string ShareCode { get; private set; }

	public static EdgegapGrant Parse(JSONNode node)
	{
		EdgegapJson.Object(node);
		EdgegapGrant edgegapGrant = new EdgegapGrant
		{
			RoomId = EdgegapJson.String(node, "roomId", 64),
			Generation = EdgegapJson.String(node, "generation", 64),
			AdmissionId = EdgegapJson.String(node, "admissionId", 64),
			Role = EdgegapJson.String(node, "role", 16),
			SteamId = EdgegapJson.String(node, "steamId", 20),
			RelayAddress = EdgegapJson.String(node, "relayAddress", 253),
			RelayPort = (ushort)EdgegapJson.Integer(node, "relayPort", 1L, 65535L),
			SessionAuthorizationToken = EdgegapJson.UInt32(node, "sessionAuthorizationToken"),
			UserAuthorizationToken = EdgegapJson.UInt32(node, "userAuthorizationToken"),
			ExpiresAt = EdgegapJson.Integer(node, "expiresAt", 1L),
			AdmissionProof = EdgegapJson.String(node, "admissionProof"),
			RoomDescriptor = EdgegapJson.String(node, "roomDescriptor"),
			ShareCode = (node["shareCode"].IsString ? node["shareCode"].Value : null)
		};
		if ((edgegapGrant.Role != "Host" && edgegapGrant.Role != "Player") || !ulong.TryParse(edgegapGrant.SteamId, out var result) || result == 0L || Uri.CheckHostName(edgegapGrant.RelayAddress) == UriHostNameType.Unknown)
		{
			throw new EdgegapApiException("INVALID_RESPONSE", 0L);
		}
		return edgegapGrant;
	}
}
