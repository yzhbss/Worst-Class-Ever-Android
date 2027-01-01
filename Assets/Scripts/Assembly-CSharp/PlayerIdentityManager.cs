using System;
using System.IO;
using MemoryPack;
using UnityEngine;

public static class PlayerIdentityManager
{
	private const string PLAYER_ID_FILE_NAME = "PlayerIdentity.bytes";

	private static readonly string mSaveDir = Application.dataPath.Substring(0, Application.dataPath.LastIndexOf("/", StringComparison.Ordinal)) + "/SavesDir/";

	private static string mPlayerID;

	public static string PlayerID
	{
		get
		{
			if (string.IsNullOrEmpty(mPlayerID))
			{
				mPlayerID = LoadOrCreatePlayerID();
			}
			return mPlayerID;
		}
	}

	private static string LoadOrCreatePlayerID()
	{
		string path = Path.Combine(mSaveDir, "PlayerIdentity.bytes");
		try
		{
			if (File.Exists(path))
			{
				PlayerIdentityData playerIdentityData = MemoryPackSerializer.Deserialize<PlayerIdentityData>(File.ReadAllBytes(path));
				if (playerIdentityData != null && Guid.TryParse(playerIdentityData.PlayerID, out var _))
				{
					return playerIdentityData.PlayerID;
				}
			}
			string text = Guid.NewGuid().ToString("N");
			Directory.CreateDirectory(mSaveDir);
			byte[] bytes = MemoryPackSerializer.Serialize<PlayerIdentityData>(new PlayerIdentityData
			{
				PlayerID = text
			});
			File.WriteAllBytes(path, bytes);
			return text;
		}
		catch (Exception arg)
		{
			Debug.LogError($"LoadOrCreatePlayerID failed: {arg}");
			return Guid.NewGuid().ToString("N");
		}
	}
}
