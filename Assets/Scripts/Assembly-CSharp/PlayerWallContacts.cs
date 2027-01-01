using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("")]
public sealed class PlayerWallContacts : MonoBehaviour
{
	internal sealed class Frame
	{
		public ContactPoint[] points = new ContactPoint[4];

		public int count;

		public float time;

		public bool overflow;
	}

	private readonly Dictionary<Collider, Frame> frames = new Dictionary<Collider, Frame>();

	private readonly List<Collider> expired = new List<Collider>();

	internal Dictionary<Collider, Frame>.ValueCollection Frames => frames.Values;

	private void OnCollisionEnter(Collision collision)
	{
		Capture(collision);
	}

	private void OnCollisionStay(Collision collision)
	{
		Capture(collision);
	}

	private void OnCollisionExit(Collision collision)
	{
		if (collision.collider != null)
		{
			frames.Remove(collision.collider);
		}
	}

	private void Capture(Collision collision)
	{
		if (!frames.TryGetValue(collision.collider, out var value))
		{
			value = new Frame();
			frames.Add(collision.collider, value);
		}
		int num = Mathf.Min(128, collision.contactCount);
		if (num > value.points.Length)
		{
			Array.Resize(ref value.points, Mathf.NextPowerOfTwo(num));
		}
		value.count = collision.GetContacts(value.points);
		value.time = Time.fixedTime;
		value.overflow = collision.contactCount > value.points.Length;
	}

	private void FixedUpdate()
	{
		expired.Clear();
		float num = Mathf.Max(0.1f, Time.fixedDeltaTime * 3f);
		foreach (KeyValuePair<Collider, Frame> frame in frames)
		{
			if (frame.Key == null || Time.fixedTime - frame.Value.time > num)
			{
				expired.Add(frame.Key);
			}
		}
		foreach (Collider item in expired)
		{
			frames.Remove(item);
		}
	}

	private void OnDisable()
	{
		frames.Clear();
	}
}
