public interface IComponent
{
	bool IsActive { get; set; }

	void Wake(bool wake);

	void OnActive();

	void OnPassive();

	void Refresh();

	void OnRecycle();
}
