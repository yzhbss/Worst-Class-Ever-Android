using System.Collections.Generic;

namespace YouMe
{
	internal sealed class LRUCache<TKey, TValue>
	{
		private struct LRUNode
		{
			public readonly TKey Key;

			public TValue Value;

			public LRUNode(TKey key, TValue value)
			{
				Key = key;
				Value = value;
			}
		}

		private readonly int _capacity;

		private readonly Dictionary<TKey, LinkedListNode<LRUNode>> _cacheMap;

		private readonly LinkedList<LRUNode> _lruList;

		private readonly IEqualityComparer<TKey> _comparer;

		public LRUCache(int capacity, IEqualityComparer<TKey> comparer)
		{
			_capacity = capacity;
			IEqualityComparer<TKey> comparer2;
			if (comparer == null)
			{
				IEqualityComparer<TKey> equalityComparer = EqualityComparer<TKey>.Default;
				comparer2 = equalityComparer;
			}
			else
			{
				comparer2 = comparer;
			}
			_comparer = comparer2;
			_cacheMap = new Dictionary<TKey, LinkedListNode<LRUNode>>(_comparer);
			_lruList = new LinkedList<LRUNode>();
		}

		public bool TryGetValue(TKey key, out TValue value)
		{
			value = default;
			if (!_cacheMap.TryGetValue(key, out var value2))
			{
				return false;
			}
			_lruList.Remove(value2);
			_lruList.AddFirst(value2);
			value = value2.Value.Value;
			return true;
		}

		public void Add(TKey key, TValue value)
		{
			if (_cacheMap.TryGetValue(key, out var value2))
			{
				_lruList.Remove(value2);
				LinkedListNode<LRUNode> linkedListNode = new LinkedListNode<LRUNode>(new LRUNode(key, value));
				_lruList.AddFirst(linkedListNode);
				_cacheMap[key] = linkedListNode;
				return;
			}
			if (_cacheMap.Count >= _capacity && _capacity > 0)
			{
				LinkedListNode<LRUNode> last = _lruList.Last;
				if (last != null)
				{
					_cacheMap.Remove(last.Value.Key);
					_lruList.RemoveLast();
				}
			}
			LinkedListNode<LRUNode> linkedListNode2 = new LinkedListNode<LRUNode>(new LRUNode(key, value));
			_lruList.AddFirst(linkedListNode2);
			_cacheMap[key] = linkedListNode2;
		}

		public void Clear()
		{
			_cacheMap.Clear();
			_lruList.Clear();
		}
	}
}
