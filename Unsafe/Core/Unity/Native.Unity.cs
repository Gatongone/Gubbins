using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Unity.Collections.LowLevel.Unsafe;

namespace Gubbins.Unsafe;

/// <summary>
/// Unity memory operations.
/// </summary>
/// <remarks>
/// This file is compiled into <c>Gubbins.Unsafe.dll</c> only by the UnityBuild flavour; the
/// ordinary build removes it and uses <c>Native.Builtin.cs</c> instead. It lives under Core so
/// Unity's asmdef never compiles it into a separate assembly: a partial class cannot supply
/// methods across assembly boundaries.
/// </remarks>
unsafe partial class Native
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint GetFieldOffset(FieldInfo fieldInfo) => (uint) UnsafeUtility.GetFieldOffset(fieldInfo);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint GetStackSize<T>() => GetStackSize(typeof(T));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint GetStackSize(Type type) => type.CheckType().IsValueType ? (uint) UnsafeUtility.SizeOf(type) : (uint) IntPtr.Size;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void CopyMemory(void* source, void* destination, uint offset) => UnsafeUtility.MemCpy(destination, source, offset);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SetObjectAddress(object source, void* destination) => UnsafeUtility.CopyObjectAddressToPtr(source, destination);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T ConvertToStructure<T>(void* ptr) => UnsafeUtility.ReadArrayElement<T>(ptr, 0);
}
