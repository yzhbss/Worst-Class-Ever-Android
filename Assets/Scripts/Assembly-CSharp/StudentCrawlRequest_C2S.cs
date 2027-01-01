using Mirror;
using UnityEngine;

public struct StudentCrawlRequest_C2S : NetworkMessage
{
	public ulong unitUID;

	public bool crawling;

	public bool hasStandUpPosition;

	public Vector3 standUpPosition;
}
