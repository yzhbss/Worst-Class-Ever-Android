public abstract class PoolT
{
	public abstract void Init(int capacity);

	public abstract void Release(int keep = 0);

	public abstract void Populate(int amount);

	public abstract void Dispose();
}
