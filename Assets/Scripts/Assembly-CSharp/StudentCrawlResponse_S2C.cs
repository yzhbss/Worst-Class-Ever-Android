using Mirror;
using UnityEngine;

public struct StudentCrawlResponse_S2C : NetworkMessage
{
	public ulong unitUID;

	public bool crawling;

	public bool hasStandUpPosition;

	public Vector3 standUpPosition;
}
