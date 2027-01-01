using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CleaningInteriorGround : MonoBehaviour
{
	[SerializeField]
	[HideInInspector]
	private Vector3[] localPoints = Array.Empty<Vector3>();

	public IReadOnlyList<Vector3> LocalPoints => localPoints;
}
