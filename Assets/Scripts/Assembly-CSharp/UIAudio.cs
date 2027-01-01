using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class UIAudio
{
	private static GameObject s_LastHoverOwner;

	private static int s_LastHoverFrame = -1;

	public static void PlayHoverSfx(GameObject owner)
	{
		if (!(owner == null) && (!(s_LastHoverOwner == owner) || s_LastHoverFrame != Time.frameCount))
		{
			s_LastHoverOwner = owner;
			s_LastHoverFrame = Time.frameCount;
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_UIButtonHover_sfx);
		}
	}

	public static void PlayClickSfx()
	{
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_UIButtonClick_sfx);
	}

	internal static void PlayGamepadSubmitSfx(GameObject target)
	{
		if (target == null || !target.activeInHierarchy || (target.TryGetComponent<Selectable>(out var component) && (!component.isActiveAndEnabled || !component.IsInteractable())))
		{
			return;
		}
		ISubmitHandler[] components = target.GetComponents<ISubmitHandler>();
		foreach (ISubmitHandler submitHandler in components)
		{
			if (!(submitHandler is Behaviour { isActiveAndEnabled: false }) && (!(submitHandler is EventTrigger eventTrigger) || eventTrigger.triggers.Exists((EventTrigger.Entry entry) => entry.eventID == EventTriggerType.Submit)))
			{
				PlayClickSfx();
				break;
			}
		}
	}
}
