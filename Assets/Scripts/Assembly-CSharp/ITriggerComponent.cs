using UnityEngine;

public interface ITriggerComponent
{
	void OnTriggerEnter(Unit otherUnit, Collider other);

	void OnTriggerExit(Unit otherUnit, Collider other);

	void OnTriggerStay(Unit otherUnit, Collider other);

	void OnTriggerEnter(Collider other);

	void OnTriggerExit(Collider other);

	void OnTriggerStay(Collider other);
}
