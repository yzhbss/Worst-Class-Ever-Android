using UnityEngine;
using UnityEngine.Serialization;
using WorstClassEver.Music;

public class PlaygroundBroadcastConfig : MonoBehaviour
{
	[FormerlySerializedAs("useBusTvMusic")]
	[SerializeField]
	private BroadcastMusicMode musicMode;

	[SerializeField]
	private AudioEvents defaultMusic = AudioEvents.bgm_child;

	[SerializeField]
	private AudioEvents prankMusic = AudioEvents.bgm_FriendsWine;

	[SerializeField]
	private MusicBeatSettings friendsWineBeat;

	[SerializeField]
	private Transform friendsWineSpeaker;

	public BroadcastMusicMode MusicMode => musicMode;

	public AudioEvents DefaultMusic => defaultMusic;

	public AudioEvents PrankMusic => prankMusic;

	public MusicBeatSettings FriendsWineBeat => friendsWineBeat;

	public Transform SpeakerVisual => friendsWineSpeaker;
}
