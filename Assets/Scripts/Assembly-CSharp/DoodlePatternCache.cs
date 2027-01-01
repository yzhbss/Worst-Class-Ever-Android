using System.Collections.Generic;

internal sealed class DoodlePatternCache
{
	private readonly Dictionary<(int, DoodleItemArtwork), DoodlePropPattern> patterns = new Dictionary<(int, DoodleItemArtwork), DoodlePropPattern>();

	internal DoodlePropPattern Get(int subject, DoodleItemArtwork artwork)
	{
		if (subject == 0 && artwork == null)
		{
			return null;
		}
		(int, DoodleItemArtwork) key = (subject, artwork);
		if (patterns.TryGetValue(key, out var value))
		{
			return value;
		}
		value = DoodlePropPattern.Load(subject, artwork);
		if (value != null)
		{
			patterns.Add(key, value);
		}
		return value;
	}

	internal void Clear()
	{
		foreach (DoodlePropPattern value in patterns.Values)
		{
			value.ReleasePreview();
		}
		patterns.Clear();
	}
}
