using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class RadioBroadcastConfig : MonoBehaviour
{
	public List<Renderer> rendererList = new List<Renderer>();

	public Material originalMaterial;

	public Material ghostMaterial;

	internal event Action ActivityChanged;

	private void OnEnable()
	{
		ActivityChanged?.Invoke();
	}

	private void OnDisable()
	{
		ActivityChanged?.Invoke();
	}
}
