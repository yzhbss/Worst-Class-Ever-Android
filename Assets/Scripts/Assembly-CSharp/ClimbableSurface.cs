using UnityEngine;

[DisallowMultipleComponent]
public sealed class ClimbableSurface : MonoBehaviour
{
	[Min(0.1f)]
	public float climbSpeed = 1.5f;
}
