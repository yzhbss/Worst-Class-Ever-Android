namespace WorstClassEver.Modding
{
	public sealed class ModPatchTarget
	{
		public string AssemblyName;

		public string TypeName;

		public string MethodName;

		public string[] ArgumentTypes;

		public string PatchKind;

		public bool HighRisk;

		public string BaseKey => AssemblyName + ":" + TypeName + "." + MethodName;

		public string Display => TypeName + "." + MethodName + "(" + ((ArgumentTypes == null) ? ModText.Get("OverloadUnknown") : string.Join(", ", ArgumentTypes)) + ")";
	}
}
