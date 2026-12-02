#if !UNITY // Unity got itself unsafe operations
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Gubbins.Unsafe;

unsafe partial class Native
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, uint> s_SizeOfMaps = new();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint DynamicSizeOf(Type type)
    {
        if (s_SizeOfMaps.TryGetValue(type, out var size))
            return size;

        var dynamicSizeOf = new System.Reflection.Emit.DynamicMethod("GetManagedSizeImpl", typeof(uint), null, true);
        var generator = dynamicSizeOf.GetILGenerator();

        generator.Emit(System.Reflection.Emit.OpCodes.Sizeof, type);
        generator.Emit(System.Reflection.Emit.OpCodes.Ret);

        var sizeOfFunc = (Func<uint>) dynamicSizeOf.CreateDelegate(typeof(Func<uint>));
        size = (uint) checked((int) sizeOfFunc());
        s_SizeOfMaps.TryAdd(type, size);
        return size;
    }

    /// <summary>
    /// Gets the byte offset of a field within its declaring type.
    /// </summary>
    /// <param name="fieldInfo">The field metadata.</param>
    /// <returns>The field offset in bytes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint GetFieldOffset(FieldInfo fieldInfo)
    {
        var headOffset = fieldInfo.DeclaringType!.CheckType().IsValueType ? 0 : IntPtr.Size;
        return (uint) ((Marshal.ReadInt32(fieldInfo.FieldHandle.Value + (4 + IntPtr.Size)) & 0xFFFFFF) + headOffset);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
#pragma warning disable CS8500 // This takes the address of, gets the size of, or declares a pointer to a managed type
    public static T ConvertToStructure<T>(void* ptr) where T : struct => *(T*) ptr;
#pragma warning restore CS8500 // This takes the address of, gets the size of, or declares a pointer to a managed type

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SetObjectAddress(object source, void* destination) => *(IntPtr*) destination = (IntPtr) GetAddress(source);

    /// <summary>
    /// Gets the unmanaged stack size for <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The type to inspect.</typeparam>
    /// <returns>The size in bytes.</returns>
    /// <remarks>
    /// <c>sizeof(T)</c> as a JIT intrinsic: the size folds to a constant at the call site, with no reflection and no
    /// type-information lookup. Going through <see cref="GetStackSize(Type)"/> instead would emit a dynamic method and
    /// cache the result in a dictionary.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint GetStackSize<T>()
    {
#if NET5_0_OR_GREATER
        return (uint) System.Runtime.CompilerServices.Unsafe.SizeOf<T>();
#else
        return GetStackSize(typeof(T));
#endif
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint GetStackSize(Type type)
    {
        if (RuntimeFeature.IsDynamicCodeSupported)
            return DynamicSizeOf(type);
        var typeChecker = type.CheckType();
        if (!typeChecker.IsValueType)
            return (uint) IntPtr.Size;
        if (typeChecker.IsEnum)
            type = Enum.GetUnderlyingType(type);
        switch (Type.GetTypeCode(type))
        {
            case TypeCode.Boolean:  return sizeof(bool);
            case TypeCode.Byte:     return sizeof(byte);
            case TypeCode.Char:     return sizeof(char);
            case TypeCode.Decimal:  return sizeof(decimal);
            case TypeCode.Double:   return sizeof(double);
            case TypeCode.Int16:    return sizeof(short);
            case TypeCode.Int32:    return sizeof(int);
            case TypeCode.Int64:    return sizeof(long);
            case TypeCode.SByte:    return sizeof(sbyte);
            case TypeCode.Single:   return sizeof(float);
            case TypeCode.UInt16:   return sizeof(ushort);
            case TypeCode.UInt32:   return sizeof(uint);
            case TypeCode.UInt64:   return sizeof(ulong);
            case TypeCode.DateTime: return (uint) sizeof(DateTime);
            case TypeCode.String:   return (uint) IntPtr.Size;
            default:
                if (!typeChecker.IsManagedType) return (uint) Marshal.SizeOf(type);
                break;
        }

        throw new ArgumentException($"Invalid operation for managed struct. Type: {type}. ");
    }

    /// <summary>
    /// Copies bytes from one memory location to another.
    /// </summary>
    /// <param name="source">The source pointer.</param>
    /// <param name="destination">The destination pointer.</param>
    /// <param name="offset">The number of bytes to copy.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void CopyMemory(void* source, void* destination, uint offset)
    {
#if NET5_0_OR_GREATER
        System.Runtime.CompilerServices.Unsafe.CopyBlock(destination, source, offset);
#else
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            Memcpy((IntPtr) destination, (IntPtr) source, (UIntPtr) offset);
        }
        else
        {
            var src = new Span<byte>(source, (int) offset);
            var dst = new Span<byte>(destination, (int) offset);
            src.CopyTo(dst);
        }
#endif
    }

#if !NET5_0_OR_GREATER
    [DllImport("msvcrt.dll", EntryPoint = "memcpy", CallingConvention = CallingConvention.Cdecl, SetLastError = false)]
    private static extern IntPtr Memcpy(IntPtr dest, IntPtr src, UIntPtr count);
#endif
}
#endif