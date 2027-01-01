using System.Collections.Generic;
using Mirror;

public struct EnterLevelSceneResponse : NetworkMessage
{
	public int SceneID;

	public List<LevelPlayerInitData> PlayerInitData;
}
