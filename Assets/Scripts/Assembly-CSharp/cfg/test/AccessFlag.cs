using System;

namespace cfg.test
{
	[Flags]
	public enum AccessFlag
	{
		WRITE = 1,
		READ = 2,
		TRUNCATE = 4,
		NEW = 8,
		READ_WRITE = WRITE | READ
	}
}
