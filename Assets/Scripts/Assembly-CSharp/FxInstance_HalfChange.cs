using UnityEngine;

public class FxInstance_HalfChange : FxInstance
{
	protected override void OnActive()
	{
		if (base.transform == null)
		{
			return;
		}
		if (Random.Range(0, 100) < 50)
		{
			if (base.transform.childCount > 0)
			{
				for (int i = 0; i < base.transform.childCount; i++)
				{
					base.transform.GetChild(i).SafeSetActive(active: false);
				}
			}
		}
		else if (base.transform.childCount > 0)
		{
			for (int j = 0; j < base.transform.childCount; j++)
			{
				base.transform.GetChild(j).SafeSetActive(active: true);
			}
		}
	}
}
