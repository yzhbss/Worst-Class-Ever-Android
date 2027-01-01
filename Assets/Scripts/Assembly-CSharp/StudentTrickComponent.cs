using System.Collections.Generic;
using Cysharp.Threading.Tasks;

public class StudentTrickComponent : UnitComponent
{
	public bool isSettedFood;

	public List<int> trickList = new List<int>();

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		trickList.Clear();
		trickList.Add(5001);
		trickList.Add(5002);
		trickList.Add(5007);
		trickList.Add(5003);
		isSettedFood = false;
	}

	public async UniTask SetFoodToDrawer(DrawerComponent drawer)
	{
		if (!trickList.IsNullOrEmpty())
		{
			await drawer.InitItemList(trickList);
			isSettedFood = true;
		}
	}
}
