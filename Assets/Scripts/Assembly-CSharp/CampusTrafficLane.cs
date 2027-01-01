using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class CampusTrafficLane
{
	private readonly struct Trip
	{
		internal readonly int car;

		internal readonly double enter;

		internal readonly double pass;

		internal readonly double exit;

		internal readonly double brakeAt;

		internal readonly bool queued;

		internal Trip(int car, double enter, double pass, double exit, bool queued, double brakeAt)
		{
			this.car = car;
			this.enter = enter;
			this.pass = pass;
			this.exit = exit;
			this.queued = queued;
			this.brakeAt = brakeAt;
		}
	}

	private readonly CampusCarComponent[] cars;

	private readonly List<Trip> active = new List<Trip>();

	private readonly double[] availableAt;

	private readonly bool[] driving;

	private readonly ulong laneId;

	private readonly double greenTime;

	private readonly double period;

	private readonly double length;

	private readonly double stop;

	private readonly double speed;

	private readonly double spacing;

	private readonly double ramp;

	private readonly double entryInterval;

	private double epoch = double.NaN;

	private double previousAge;

	private double nextEntry;

	private double lastPass;

	private ulong seed;

	private uint sequence;

	internal bool HasRoomForQueue
	{
		get
		{
			if (stop > (double)(cars.Length - 1) * spacing + 5.0)
			{
				return stop < length;
			}
			return false;
		}
	}

	internal CampusTrafficLane(CampusCarComponent[] cars, ulong laneId, float green, float red)
	{
		this.cars = cars;
		this.laneId = laneId;
		availableAt = new double[cars.Length];
		driving = new bool[cars.Length];
		greenTime = green;
		period = (double)green + (double)red;
		length = cars[0].RouteLength;
		speed = cars[0].CruiseSpeed;
		float num = float.NegativeInfinity;
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		foreach (CampusCarComponent campusCarComponent in cars)
		{
			campusCarComponent.GetApproachDimensions(out var nose, out var b);
			num3 = Mathf.Max(num3, nose);
			num4 = Mathf.Max(num4, b);
			if (campusCarComponent.RouteStopPosition > num)
			{
				num = campusCarComponent.RouteStopPosition;
				num2 = nose;
			}
		}
		stop = num - (num3 - num2);
		spacing = (double)num4 + 1.5;
		ramp = Math.Min(cars[0].BrakeTime, 2.0 * stop / speed);
		entryInterval = (length / speed + (double)red * 0.5) / (double)cars.Length;
	}

	internal void Update(double age, double signalEpoch, bool instant)
	{
		if (signalEpoch != epoch || age < previousAge)
		{
			previousAge = age;
			epoch = signalEpoch;
			seed = (ulong)BitConverter.DoubleToInt64Bits(epoch) ^ laneId;
			sequence = 0u;
			nextEntry = -2.0 * period;
			lastPass = double.NegativeInfinity;
			active.Clear();
			for (int i = 0; i < availableAt.Length; i++)
			{
				availableAt[i] = nextEntry;
			}
		}
		double num = previousAge;
		previousAge = age;
		while (active.Count > 0 && active[0].exit <= age)
		{
			active.RemoveAt(0);
		}
		while (nextEntry <= age)
		{
			int num2 = 0;
			for (int j = 1; j < availableAt.Length; j++)
			{
				if (availableAt[j] < availableAt[num2])
				{
					num2 = j;
				}
			}
			double num3 = Math.Max(nextEntry, availableAt[num2]);
			if (num3 > age)
			{
				break;
			}
			double num4 = num3 + stop / speed;
			double num5 = Math.Max(spacing / speed + ramp * 0.5, Mathf.Lerp(1.05f, 1.65f, CampusCrosswalkComponent.Variation(seed, sequence, 1u)));
			double num6 = GreenAtOrAfter(Math.Max(num4, lastPass + num5));
			bool flag = num6 > num4;
			if (flag)
			{
				num6 = GreenAtOrAfter(Math.Max(num6, num4 + ramp * 0.5));
			}
			double num7 = num6 + (length - stop) / speed + (flag ? (ramp * 0.5) : 0.0);
			double brakeAt = ((num4 > lastPass && GreenAtOrAfter(num4) > num4) ? (num4 - ramp * 0.5) : double.PositiveInfinity);
			if (num7 > age)
			{
				active.Add(new Trip(num2, num3, num6, num7, flag, brakeAt));
			}
			availableAt[num2] = num7;
			lastPass = num6;
			nextEntry = num3 + Math.Max(2.0, entryInterval * (double)Mathf.Lerp(0.72f, 1.28f, CampusCrosswalkComponent.Variation(seed, sequence, 2u)));
			sequence++;
		}
		Array.Clear(driving, 0, driving.Length);
		double num8 = double.PositiveInfinity;
		double num9 = 0.0;
		foreach (Trip item in active)
		{
			double num10 = Sample(item, age, out var velocity);
			double num11 = num8 - spacing;
			if (num10 > num11)
			{
				num10 = num11;
				velocity = num9;
			}
			bool beginsBraking = num <= item.brakeAt && age > item.brakeAt && age < item.pass && num11 >= stop;
			cars[item.car].SetScheduledPose((float)num10, (float)velocity, instant, beginsBraking);
			driving[item.car] = true;
			num8 = num10;
			num9 = velocity;
		}
		for (int k = 0; k < cars.Length; k++)
		{
			if (!driving[k])
			{
				cars[k].SetScheduledPose(-1f, 0f, instant);
			}
		}
	}

	private double GreenAtOrAfter(double time)
	{
		double num = time - Math.Floor(time / period) * period;
		if (!(num < greenTime))
		{
			return time + period - num;
		}
		return time;
	}

	private double Sample(Trip trip, double time, out double velocity)
	{
		velocity = speed;
		if (!trip.queued)
		{
			return (time - trip.enter) * speed;
		}
		if (time >= trip.pass)
		{
			double num = time - trip.pass;
			if (num >= ramp)
			{
				return stop + (num - ramp * 0.5) * speed;
			}
			velocity = speed * num / ramp;
			return stop + 0.5 * velocity * num;
		}
		double num2 = trip.enter + stop / speed + ramp * 0.5 - time;
		if (num2 >= ramp)
		{
			return (time - trip.enter) * speed;
		}
		if (num2 <= 0.0)
		{
			velocity = 0.0;
			return stop;
		}
		velocity = speed * num2 / ramp;
		return stop - 0.5 * velocity * num2;
	}
}
