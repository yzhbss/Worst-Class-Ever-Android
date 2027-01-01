using System;
using System.Collections.Generic;

public struct UIInterectData : IUIParam
{
	public Unit Target;

	public bool InputHandledExternally;

	public Action<List<InterectData>> BuildExternalPresentation;
}
