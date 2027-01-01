using UnityEngine;

public sealed class TeacherSwordPrototype : MonoBehaviour
{
	private TeacherMeleeComponent melee;

	public void Initialize(Unit unit, SkillComponent component)
	{
		melee = unit.GetComponent<TeacherMeleeComponent>();
	}

	public void TryAttack(bool vertical)
	{
		melee?.TryAttack(vertical);
	}
}
