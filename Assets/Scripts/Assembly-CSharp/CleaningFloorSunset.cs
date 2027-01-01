using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[Serializable]
internal sealed class CleaningFloorSunset
{
	[SerializeField]
	private CleaningSunsetSettings settings;

	[SerializeField]
	private Light sunlight;

	[SerializeField]
	private Volume grading;

	private bool active;

	private Scene settingsScene;

	private Material previousSkybox;

	private Light previousSun;

	private AmbientMode previousAmbientMode;

	private Color previousSky;

	private Color previousEquator;

	private Color previousGround;

	private Color previousFog;

	private Quaternion previousRotation;

	private Color previousLightColor;

	private float previousIntensity;

	private bool previousFogEnabled;

	private bool previousGradingEnabled;

	private FogMode previousFogMode;

	private float previousFogDensity;

	private float previousGradingWeight;

	private VolumeProfile previousProfile;

	private bool CanApply
	{
		get
		{
			if (settings != null && settings.skybox != null && settings.gradingProfile != null && sunlight != null)
			{
				return grading != null;
			}
			return false;
		}
	}

	private void ApplySettings()
	{
		sunlight.transform.rotation = Quaternion.Euler(settings.sunRotation);
		sunlight.color = settings.sunColor;
		sunlight.intensity = settings.sunIntensity;
		RenderSettings.sun = sunlight;
		RenderSettings.skybox = settings.skybox;
		RenderSettings.ambientMode = AmbientMode.Trilight;
		RenderSettings.ambientSkyColor = settings.ambientSky;
		RenderSettings.ambientEquatorColor = settings.ambientEquator;
		RenderSettings.ambientGroundColor = settings.ambientGround;
		RenderSettings.fog = settings.fogEnabled;
		RenderSettings.fogMode = FogMode.ExponentialSquared;
		RenderSettings.fogColor = settings.fogColor;
		RenderSettings.fogDensity = settings.fogDensity;
		grading.profile = settings.gradingProfile;
		grading.weight = settings.gradingWeight;
		grading.enabled = true;
	}

	internal void SetActive(bool value)
	{
		if (active == value)
		{
			return;
		}
		if (value)
		{
			if (!CanApply)
			{
				return;
			}
			settingsScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
			previousSkybox = RenderSettings.skybox;
			previousSun = RenderSettings.sun;
			previousAmbientMode = RenderSettings.ambientMode;
			previousSky = RenderSettings.ambientSkyColor;
			previousEquator = RenderSettings.ambientEquatorColor;
			previousGround = RenderSettings.ambientGroundColor;
			previousFog = RenderSettings.fogColor;
			previousFogEnabled = RenderSettings.fog;
			previousFogMode = RenderSettings.fogMode;
			previousFogDensity = RenderSettings.fogDensity;
			previousProfile = (grading.HasInstantiatedProfile() ? grading.profile : null);
			previousGradingEnabled = grading.enabled;
			previousGradingWeight = grading.weight;
			previousRotation = sunlight.transform.rotation;
			previousLightColor = sunlight.color;
			previousIntensity = sunlight.intensity;
			ApplySettings();
		}
		else
		{
			if (grading != null)
			{
				grading.enabled = previousGradingEnabled;
				grading.weight = previousGradingWeight;
				grading.profile = previousProfile;
			}
			if (sunlight != null)
			{
				sunlight.transform.rotation = previousRotation;
				sunlight.color = previousLightColor;
				sunlight.intensity = previousIntensity;
			}
			if (UnityEngine.SceneManagement.SceneManager.GetActiveScene() == settingsScene)
			{
				RenderSettings.skybox = previousSkybox;
				RenderSettings.sun = previousSun;
				RenderSettings.ambientSkyColor = previousSky;
				RenderSettings.ambientEquatorColor = previousEquator;
				RenderSettings.ambientGroundColor = previousGround;
				RenderSettings.ambientMode = previousAmbientMode;
				RenderSettings.fogColor = previousFog;
				RenderSettings.fogDensity = previousFogDensity;
				RenderSettings.fogMode = previousFogMode;
				RenderSettings.fog = previousFogEnabled;
			}
		}
		active = value;
	}
}
