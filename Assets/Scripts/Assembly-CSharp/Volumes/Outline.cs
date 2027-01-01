using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Volumes
{
	[Serializable]
	public class Outline : VolumeComponent
	{
		public BoolParameter isActive = new BoolParameter(value: true, overrideState: true);

		public ColorParameter outlineColor = new ColorParameter(new Color(4f, 4f, 2f, 1f), hdr: true, showAlpha: true, showEyeDropper: true);

		public ClampedFloatParameter outlineWidth = new ClampedFloatParameter(0.002f, 0.001f, 0.01f);

		[HideInInspector]
		public UIntParameter outlineRenderingLayerMask = new UIntParameter(2u);
	}
}
