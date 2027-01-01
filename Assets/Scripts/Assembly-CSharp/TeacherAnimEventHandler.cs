public class TeacherAnimEventHandler : AnimEventHandler
{
	public void WalkSound()
	{
		if (bindUnit != null && !bindUnit.IsStun && !(MonoSingletonT<AudioManager>.Instance == null))
		{
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_teacherFootStep_sfx, bindUnit.Position);
		}
	}
}
