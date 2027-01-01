using UnityEngine;

[DisallowMultipleComponent]
public sealed class BackpackConfig : MonoBehaviour
{
	public BackpackSettings settings;

	public MeshRenderer looseModel;

	public SkinnedMeshRenderer wornModel;

	public string skeletonRoot;

	public string[] bonePaths;
}
