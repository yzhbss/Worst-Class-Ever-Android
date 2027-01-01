using System.Buffers;
using MemoryPack;
using MemoryPack.Formatters;
using MemoryPack.Internal;
using UnityEngine;

[MemoryPackable(GenerateType.Object)]
public struct MountingPointDataNet : IMemoryPackable<MountingPointDataNet>, IMemoryPackFormatterRegister
{
	[Preserve]
	private sealed class MountingPointDataNetFormatter : MemoryPackFormatter<MountingPointDataNet>
	{
		[Preserve]
		public override void Serialize<TBufferWriter>(ref MemoryPackWriter<TBufferWriter> writer, ref MountingPointDataNet value)
		{
			MountingPointDataNet.Serialize(ref writer, ref value);
		}

		[Preserve]
		public override void Deserialize(ref MemoryPackReader reader, ref MountingPointDataNet value)
		{
			MountingPointDataNet.Deserialize(ref reader, ref value);
		}
	}

	public bool HaveValue;

	public bool IsKinematic;

	public bool IsTrigger;

	public ulong MountingUID;

	public bool IsInteraction;

	public EUnitPartType MountingPoint;

	public EUnitPartType OtherPlayerMountingPoint;

	public string LayerName;

	public bool resetLocalScale;

	public bool isSync;

	public bool UseLocalPose;

	public bool UseDrawerGrid;

	public int DrawerGridID;

	public Vector3 LocalPosition;

	public Vector3 LocalRotation;

	public Vector3 LocalScale;

	public ulong SourceDrawerUID;

	public uint BackpackOrder;

	public bool ServerSimulatedDrop;

	public bool IgnoreCampusTraffic;

	public bool Matches(MountingPointDataNet other)
	{
		if (HaveValue == other.HaveValue && IsKinematic == other.IsKinematic && IsTrigger == other.IsTrigger && MountingUID == other.MountingUID && IsInteraction == other.IsInteraction && MountingPoint == other.MountingPoint && OtherPlayerMountingPoint == other.OtherPlayerMountingPoint && LayerName == other.LayerName && resetLocalScale == other.resetLocalScale && isSync == other.isSync && SourceDrawerUID == other.SourceDrawerUID && BackpackOrder == other.BackpackOrder && ServerSimulatedDrop == other.ServerSimulatedDrop && IgnoreCampusTraffic == other.IgnoreCampusTraffic && UseLocalPose == other.UseLocalPose && UseDrawerGrid == other.UseDrawerGrid && (!UseDrawerGrid || DrawerGridID == other.DrawerGridID))
		{
			if (UseLocalPose)
			{
				if (LocalPosition == other.LocalPosition && LocalRotation == other.LocalRotation)
				{
					return LocalScale == other.LocalScale;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	static MountingPointDataNet()
	{
		RegisterFormatter();
	}

	[Preserve]
	public static void RegisterFormatter()
	{
		if (!MemoryPackFormatterProvider.IsRegistered<MountingPointDataNet>())
		{
			MemoryPackFormatterProvider.Register(new MountingPointDataNetFormatter());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<MountingPointDataNet[]>())
		{
			MemoryPackFormatterProvider.Register(new ArrayFormatter<MountingPointDataNet>());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<EUnitPartType>())
		{
			MemoryPackFormatterProvider.Register(new UnmanagedFormatter<EUnitPartType>());
		}
	}

	[Preserve]
	public static void Serialize<TBufferWriter>(ref MemoryPackWriter<TBufferWriter> writer, ref MountingPointDataNet value) where TBufferWriter : class, IBufferWriter<byte>
	{
		writer.WriteUnmanagedWithObjectHeader(20, in value.HaveValue, in value.IsKinematic, in value.IsTrigger, in value.MountingUID, in value.IsInteraction, in value.MountingPoint, in value.OtherPlayerMountingPoint);
		writer.WriteString(value.LayerName);
		writer.WriteUnmanaged(in value.resetLocalScale, in value.isSync, in value.UseLocalPose, in value.UseDrawerGrid, in value.DrawerGridID, in value.LocalPosition, in value.LocalRotation, in value.LocalScale, in value.SourceDrawerUID, in value.BackpackOrder, in value.ServerSimulatedDrop, in value.IgnoreCampusTraffic);
	}

	[Preserve]
	public static void Deserialize(ref MemoryPackReader reader, ref MountingPointDataNet value)
	{
		if (!reader.TryReadObjectHeader(out var memberCount))
		{
			value = default;
			return;
		}
		bool value2;
		bool value3;
		bool value4;
		ulong value5;
		bool value6;
		EUnitPartType value7;
		EUnitPartType value8;
		string layerName;
		bool value9;
		bool value10;
		bool value11;
		bool value12;
		int value13;
		Vector3 value14;
		Vector3 value15;
		Vector3 value16;
		ulong value17;
		uint value18;
		bool value19;
		bool value20;
		if (memberCount == 20)
		{
			reader.ReadUnmanaged<bool, bool, bool, ulong, bool, EUnitPartType, EUnitPartType>(out value2, out value3, out value4, out value5, out value6, out value7, out value8);
			layerName = reader.ReadString();
			reader.ReadUnmanaged<bool, bool, bool, bool, int, Vector3, Vector3, Vector3, ulong, uint, bool, bool>(out value9, out value10, out value11, out value12, out value13, out value14, out value15, out value16, out value17, out value18, out value19, out value20);
		}
		else
		{
			if (memberCount > 20)
			{
				MemoryPackSerializationException.ThrowInvalidPropertyCount(typeof(MountingPointDataNet), 20, memberCount);
				return;
			}
			value2 = false;
			value3 = false;
			value4 = false;
			value5 = 0uL;
			value6 = false;
			value7 = EUnitPartType.RenderRoot;
			value8 = EUnitPartType.RenderRoot;
			layerName = null;
			value9 = false;
			value10 = false;
			value11 = false;
			value12 = false;
			value13 = 0;
			value14 = default;
			value15 = default;
			value16 = default;
			value17 = 0uL;
			value18 = 0u;
			value19 = false;
			value20 = false;
			if (memberCount != 0)
			{
				reader.ReadUnmanaged<bool>(out value2);
				if (memberCount != 1)
				{
					reader.ReadUnmanaged<bool>(out value3);
					if (memberCount != 2)
					{
						reader.ReadUnmanaged<bool>(out value4);
						if (memberCount != 3)
						{
							reader.ReadUnmanaged<ulong>(out value5);
							if (memberCount != 4)
							{
								reader.ReadUnmanaged<bool>(out value6);
								if (memberCount != 5)
								{
									reader.ReadUnmanaged<EUnitPartType>(out value7);
									if (memberCount != 6)
									{
										reader.ReadUnmanaged<EUnitPartType>(out value8);
										if (memberCount != 7)
										{
											layerName = reader.ReadString();
											if (memberCount != 8)
											{
												reader.ReadUnmanaged<bool>(out value9);
												if (memberCount != 9)
												{
													reader.ReadUnmanaged<bool>(out value10);
													if (memberCount != 10)
													{
														reader.ReadUnmanaged<bool>(out value11);
														if (memberCount != 11)
														{
															reader.ReadUnmanaged<bool>(out value12);
															if (memberCount != 12)
															{
																reader.ReadUnmanaged<int>(out value13);
																if (memberCount != 13)
																{
																	reader.ReadUnmanaged<Vector3>(out value14);
																	if (memberCount != 14)
																	{
																		reader.ReadUnmanaged<Vector3>(out value15);
																		if (memberCount != 15)
																		{
																			reader.ReadUnmanaged<Vector3>(out value16);
																			if (memberCount != 16)
																			{
																				reader.ReadUnmanaged<ulong>(out value17);
																				if (memberCount != 17)
																				{
																					reader.ReadUnmanaged<uint>(out value18);
																					if (memberCount != 18)
																					{
																						reader.ReadUnmanaged<bool>(out value19);
																						if (memberCount != 19)
																						{
																							reader.ReadUnmanaged<bool>(out value20);
																							_ = 20;
																						}
																					}
																				}
																			}
																		}
																	}
																}
															}
														}
													}
												}
											}
										}
									}
								}
							}
						}
					}
				}
			}
		}
		value = new MountingPointDataNet
		{
			HaveValue = value2,
			IsKinematic = value3,
			IsTrigger = value4,
			MountingUID = value5,
			IsInteraction = value6,
			MountingPoint = value7,
			OtherPlayerMountingPoint = value8,
			LayerName = layerName,
			resetLocalScale = value9,
			isSync = value10,
			UseLocalPose = value11,
			UseDrawerGrid = value12,
			DrawerGridID = value13,
			LocalPosition = value14,
			LocalRotation = value15,
			LocalScale = value16,
			SourceDrawerUID = value17,
			BackpackOrder = value18,
			ServerSimulatedDrop = value19,
			IgnoreCampusTraffic = value20
		};
	}
}
