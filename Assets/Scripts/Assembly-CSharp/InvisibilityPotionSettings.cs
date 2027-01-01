using System;
using UnityEngine;

[Serializable]
public class InvisibilityPotionSettings
{
	[InspectorName("轮廓颜色")]
	public Color tint = new Color(0.72f, 0.82f, 0.86f, 1f);

	public void ApplyTo(Material material)
	{
		material.SetColor("_CloakTint", tint);
		material.SetFloat("_EdgeOpacity", ConfigManager.PlayerEffectSetting.invisibilityEdgeOpacity);
		material.SetFloat("_EdgeWidthPixels", ConfigManager.PlayerEffectSetting.invisibilityEdgeWidth);
		material.SetFloat("_DistortionPixels", ConfigManager.PlayerEffectSetting.invisibilityDistortion);
		material.SetFloat("_RefractionStrength", ConfigManager.PlayerEffectSetting.invisibilityRefraction);
		material.SetFloat("_RippleContrast", ConfigManager.PlayerEffectSetting.invisibilityRippleContrast);
		material.SetFloat("_RippleSpeed", ConfigManager.PlayerEffectSetting.invisibilityRippleSpeed);
	}
}
