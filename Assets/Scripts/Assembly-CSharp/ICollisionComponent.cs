using UnityEngine;

public interface ICollisionComponent
{
	void OnCollisionEnter(Unit otherUnit, Collision other);

	void OnCollisionExit(Unit otherUnit, Collision other);

	void OnCollisionStay(Unit otherUnit, Collision other);

	void OnCollisionEnter(Collision other);

	void OnCollisionExit(Collision other);

	void OnCollisionStay(Collision other);
}
