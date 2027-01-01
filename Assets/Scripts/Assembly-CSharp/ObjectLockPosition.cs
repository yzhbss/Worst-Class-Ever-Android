using UnityEngine;

public class ObjectLockPosition : MonoBehaviour
{
	public Transform mappedTarget;

	private void Update()
	{
		base.transform.position = mappedTarget.position;
	}
}
