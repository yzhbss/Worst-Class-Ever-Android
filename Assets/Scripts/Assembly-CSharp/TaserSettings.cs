using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "TaserSettings", menuName = "Game/吹箭表现")]
public sealed class TaserSettings : ScriptableObject
{
	[Tooltip("飞行时使用的弹体外观，原点位于箭尖附近。")]
	public GameObject projectilePrefab;

	[FormerlySerializedAs("electricMaterial")]
	public Material trailMaterial;

	[FormerlySerializedAs("electricColor")]
	public Color trailColor = Color.white;

	public int characterHitEffectID = 100002;

	public int environmentHitEffectID = 100003;

	public AudioEvents launchSound = AudioEvents.sfx_TaserFire_sfx;

	public AudioEvents hitSound = AudioEvents.sfx_TaserHit_sfx;

	[Header("瞄准镜头")]
	[Range(1f, 179f)]
	public float aimFieldOfView = 35f;

	[Min(1f)]
	public float aimTransitionSpeed = 160f;

	public static TaserSettings Instance => ConfigManager.TaserSetting;
}
