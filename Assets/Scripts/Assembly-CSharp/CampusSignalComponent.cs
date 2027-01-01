public sealed class CampusSignalComponent : UnitComponent
{
	internal void SetWalk(bool walk)
	{
		CampusSignalConfig campusSignalConfig = (CampusSignalConfig)base.owner.model;
		campusSignalConfig.redLight.SetActive(!walk);
		campusSignalConfig.greenLight.SetActive(walk);
		if (campusSignalConfig.vehicleRedLight != null)
		{
			campusSignalConfig.vehicleRedLight.SetActive(walk);
		}
		if (campusSignalConfig.vehicleGreenLight != null)
		{
			campusSignalConfig.vehicleGreenLight.SetActive(!walk);
		}
	}
}
