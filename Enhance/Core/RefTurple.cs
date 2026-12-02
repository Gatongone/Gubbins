namespace Gubbins.Enhance;

public readonly ref struct RefTuple<T1, T2>
#if NET9_0_OR_GREATER
    : IEquatable<RefTuple<T1, T2>>
#endif
{
#if !NET7_0_OR_GREATER
    // Ref fields require a .NET 7+ runtime (CS9064). A one-element Span<T> aliases the same storage and is available on every supported target.
    private readonly Span<T1> m_Item1;
    private readonly Span<T2> m_Item2;

    public ref T1 Item1 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item1);
    public ref T2 Item2 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item2);
#else
    public readonly ref T1 Item1;
    public readonly ref T2 Item2;
#endif

    public RefTuple(ref T1 item1, ref T2 item2)
    {
#if !NET7_0_OR_GREATER
        m_Item1 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item1, 1);
        m_Item2 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item2, 1);
#else
        Item1 = ref item1;
        Item2 = ref item2;
#endif
    }

    public override bool Equals(object? o) => false;

    public bool Equals(RefTuple<T1, T2> other) => EqualityComparer<T1>.Default.Equals(Item1, other.Item1) && EqualityComparer<T2>.Default.Equals(Item2, other.Item2);

    public override int GetHashCode() => HashCode.Combine(Item1!, Item2!);

    public static bool operator ==(RefTuple<T1, T2> left, RefTuple<T1, T2> right) => left.Equals(right);

    public static bool operator !=(RefTuple<T1, T2> left, RefTuple<T1, T2> right) => !left.Equals(right);
}

public readonly ref struct RefTuple<T1, T2, T3>
#if NET9_0_OR_GREATER
    : IEquatable<RefTuple<T1, T2, T3>>
#endif
{
#if !NET7_0_OR_GREATER
    // Ref fields require a .NET 7+ runtime (CS9064). A one-element Span<T> aliases the same storage and is available on every supported target.
    private readonly Span<T1> m_Item1;
    private readonly Span<T2> m_Item2;
    private readonly Span<T3> m_Item3;

    public ref T1 Item1 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item1);
    public ref T2 Item2 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item2);
    public ref T3 Item3 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item3);
#else
    public readonly ref T1 Item1;
    public readonly ref T2 Item2;
    public readonly ref T3 Item3;
#endif

    public RefTuple(ref T1 item1, ref T2 item2, ref T3 item3)
    {
#if !NET7_0_OR_GREATER
        m_Item1 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item1, 1);
        m_Item2 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item2, 1);
        m_Item3 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item3, 1);
#else
        Item1 = ref item1;
        Item2 = ref item2;
        Item3 = ref item3;
#endif
    }

    public override bool Equals(object? o) => false;

    public bool Equals(RefTuple<T1, T2, T3> other) => EqualityComparer<T1>.Default.Equals(Item1, other.Item1) && EqualityComparer<T2>.Default.Equals(Item2, other.Item2) && EqualityComparer<T3>.Default.Equals(Item3, other.Item3);

    public override int GetHashCode() => HashCode.Combine(Item1!, Item2!, Item3!);

    public static bool operator ==(RefTuple<T1, T2, T3> left, RefTuple<T1, T2, T3> right) => left.Equals(right);

    public static bool operator !=(RefTuple<T1, T2, T3> left, RefTuple<T1, T2, T3> right) => !left.Equals(right);
}

public readonly ref struct RefTuple<T1, T2, T3, T4>
#if NET9_0_OR_GREATER
    : IEquatable<RefTuple<T1, T2, T3, T4>>
#endif
{
#if !NET7_0_OR_GREATER
    // Ref fields require a .NET 7+ runtime (CS9064). A one-element Span<T> aliases the same storage and is available on every supported target.
    private readonly Span<T1> m_Item1;
    private readonly Span<T2> m_Item2;
    private readonly Span<T3> m_Item3;
    private readonly Span<T4> m_Item4;

    public ref T1 Item1 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item1);
    public ref T2 Item2 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item2);
    public ref T3 Item3 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item3);
    public ref T4 Item4 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item4);
#else
    public readonly ref T1 Item1;
    public readonly ref T2 Item2;
    public readonly ref T3 Item3;
    public readonly ref T4 Item4;
#endif

    public RefTuple(ref T1 item1, ref T2 item2, ref T3 item3, ref T4 item4)
    {
#if !NET7_0_OR_GREATER
        m_Item1 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item1, 1);
        m_Item2 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item2, 1);
        m_Item3 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item3, 1);
        m_Item4 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item4, 1);
#else
        Item1 = ref item1;
        Item2 = ref item2;
        Item3 = ref item3;
        Item4 = ref item4;
#endif
    }

    public override bool Equals(object? o) => false;

    public bool Equals(RefTuple<T1, T2, T3, T4> other) => EqualityComparer<T1>.Default.Equals(Item1, other.Item1) && EqualityComparer<T2>.Default.Equals(Item2, other.Item2) && EqualityComparer<T3>.Default.Equals(Item3, other.Item3) && EqualityComparer<T4>.Default.Equals(Item4, other.Item4);

    public override int GetHashCode() => HashCode.Combine(Item1!, Item2!, Item3!, Item4!);

    public static bool operator ==(RefTuple<T1, T2, T3, T4> left, RefTuple<T1, T2, T3, T4> right) => left.Equals(right);

    public static bool operator !=(RefTuple<T1, T2, T3, T4> left, RefTuple<T1, T2, T3, T4> right) => !left.Equals(right);
}

public readonly ref struct RefTuple<T1, T2, T3, T4, T5>
#if NET9_0_OR_GREATER
    : IEquatable<RefTuple<T1, T2, T3, T4, T5>>
#endif
{
#if !NET7_0_OR_GREATER
    // Ref fields require a .NET 7+ runtime (CS9064). A one-element Span<T> aliases the same storage and is available on every supported target.
    private readonly Span<T1> m_Item1;
    private readonly Span<T2> m_Item2;
    private readonly Span<T3> m_Item3;
    private readonly Span<T4> m_Item4;
    private readonly Span<T5> m_Item5;

    public ref T1 Item1 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item1);
    public ref T2 Item2 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item2);
    public ref T3 Item3 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item3);
    public ref T4 Item4 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item4);
    public ref T5 Item5 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item5);
#else
    public readonly ref T1 Item1;
    public readonly ref T2 Item2;
    public readonly ref T3 Item3;
    public readonly ref T4 Item4;
    public readonly ref T5 Item5;
#endif

    public RefTuple(ref T1 item1, ref T2 item2, ref T3 item3, ref T4 item4, ref T5 item5)
    {
#if !NET7_0_OR_GREATER
        m_Item1 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item1, 1);
        m_Item2 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item2, 1);
        m_Item3 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item3, 1);
        m_Item4 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item4, 1);
        m_Item5 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item5, 1);
#else
        Item1 = ref item1;
        Item2 = ref item2;
        Item3 = ref item3;
        Item4 = ref item4;
        Item5 = ref item5;
#endif
    }

    public override bool Equals(object? o) => false;

    public bool Equals(RefTuple<T1, T2, T3, T4, T5> other) => EqualityComparer<T1>.Default.Equals(Item1, other.Item1) && EqualityComparer<T2>.Default.Equals(Item2, other.Item2) && EqualityComparer<T3>.Default.Equals(Item3, other.Item3) && EqualityComparer<T4>.Default.Equals(Item4, other.Item4) && EqualityComparer<T5>.Default.Equals(Item5, other.Item5);

    public override int GetHashCode() => HashCode.Combine(Item1!, Item2!, Item3!, Item4!, Item5!);

    public static bool operator ==(RefTuple<T1, T2, T3, T4, T5> left, RefTuple<T1, T2, T3, T4, T5> right) => left.Equals(right);

    public static bool operator !=(RefTuple<T1, T2, T3, T4, T5> left, RefTuple<T1, T2, T3, T4, T5> right) => !left.Equals(right);
}

public readonly ref struct RefTuple<T1, T2, T3, T4, T5, T6>
#if NET9_0_OR_GREATER
    : IEquatable<RefTuple<T1, T2, T3, T4, T5, T6>>
#endif
{
#if !NET7_0_OR_GREATER
    // Ref fields require a .NET 7+ runtime (CS9064). A one-element Span<T> aliases the same storage and is available on every supported target.
    private readonly Span<T1> m_Item1;
    private readonly Span<T2> m_Item2;
    private readonly Span<T3> m_Item3;
    private readonly Span<T4> m_Item4;
    private readonly Span<T5> m_Item5;
    private readonly Span<T6> m_Item6;

    public ref T1 Item1 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item1);
    public ref T2 Item2 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item2);
    public ref T3 Item3 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item3);
    public ref T4 Item4 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item4);
    public ref T5 Item5 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item5);
    public ref T6 Item6 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item6);
#else
    public readonly ref T1 Item1;
    public readonly ref T2 Item2;
    public readonly ref T3 Item3;
    public readonly ref T4 Item4;
    public readonly ref T5 Item5;
    public readonly ref T6 Item6;
#endif

    public RefTuple(ref T1 item1, ref T2 item2, ref T3 item3, ref T4 item4, ref T5 item5, ref T6 item6)
    {
#if !NET7_0_OR_GREATER
        m_Item1 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item1, 1);
        m_Item2 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item2, 1);
        m_Item3 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item3, 1);
        m_Item4 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item4, 1);
        m_Item5 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item5, 1);
        m_Item6 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item6, 1);
#else
        Item1 = ref item1;
        Item2 = ref item2;
        Item3 = ref item3;
        Item4 = ref item4;
        Item5 = ref item5;
        Item6 = ref item6;
#endif
    }

    public override bool Equals(object? o) => false;

    public bool Equals(RefTuple<T1, T2, T3, T4, T5, T6> other) => EqualityComparer<T1>.Default.Equals(Item1, other.Item1) && EqualityComparer<T2>.Default.Equals(Item2, other.Item2) && EqualityComparer<T3>.Default.Equals(Item3, other.Item3) && EqualityComparer<T4>.Default.Equals(Item4, other.Item4) && EqualityComparer<T5>.Default.Equals(Item5, other.Item5) && EqualityComparer<T6>.Default.Equals(Item6, other.Item6);

    public override int GetHashCode() => HashCode.Combine(Item1!, Item2!, Item3!, Item4!, Item5!, Item6!);

    public static bool operator ==(RefTuple<T1, T2, T3, T4, T5, T6> left, RefTuple<T1, T2, T3, T4, T5, T6> right) => left.Equals(right);

    public static bool operator !=(RefTuple<T1, T2, T3, T4, T5, T6> left, RefTuple<T1, T2, T3, T4, T5, T6> right) => !left.Equals(right);
}

public readonly ref struct RefTuple<T1, T2, T3, T4, T5, T6, T7>
#if NET9_0_OR_GREATER
    : IEquatable<RefTuple<T1, T2, T3, T4, T5, T6, T7>>
#endif
{
#if !NET7_0_OR_GREATER
    // Ref fields require a .NET 7+ runtime (CS9064). A one-element Span<T> aliases the same storage and is available on every supported target.
    private readonly Span<T1> m_Item1;
    private readonly Span<T2> m_Item2;
    private readonly Span<T3> m_Item3;
    private readonly Span<T4> m_Item4;
    private readonly Span<T5> m_Item5;
    private readonly Span<T6> m_Item6;
    private readonly Span<T7> m_Item7;

    public ref T1 Item1 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item1);
    public ref T2 Item2 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item2);
    public ref T3 Item3 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item3);
    public ref T4 Item4 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item4);
    public ref T5 Item5 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item5);
    public ref T6 Item6 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item6);
    public ref T7 Item7 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item7);
#else
    public readonly ref T1 Item1;
    public readonly ref T2 Item2;
    public readonly ref T3 Item3;
    public readonly ref T4 Item4;
    public readonly ref T5 Item5;
    public readonly ref T6 Item6;
    public readonly ref T7 Item7;
#endif

    public RefTuple(ref T1 item1, ref T2 item2, ref T3 item3, ref T4 item4, ref T5 item5, ref T6 item6, ref T7 item7)
    {
#if !NET7_0_OR_GREATER
        m_Item1 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item1, 1);
        m_Item2 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item2, 1);
        m_Item3 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item3, 1);
        m_Item4 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item4, 1);
        m_Item5 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item5, 1);
        m_Item6 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item6, 1);
        m_Item7 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item7, 1);
#else
        Item1 = ref item1;
        Item2 = ref item2;
        Item3 = ref item3;
        Item4 = ref item4;
        Item5 = ref item5;
        Item6 = ref item6;
        Item7 = ref item7;
#endif
    }

    public override bool Equals(object? o) => false;

    public bool Equals(RefTuple<T1, T2, T3, T4, T5, T6, T7> other) => EqualityComparer<T1>.Default.Equals(Item1, other.Item1) && EqualityComparer<T2>.Default.Equals(Item2, other.Item2) && EqualityComparer<T3>.Default.Equals(Item3, other.Item3) && EqualityComparer<T4>.Default.Equals(Item4, other.Item4) && EqualityComparer<T5>.Default.Equals(Item5, other.Item5) && EqualityComparer<T6>.Default.Equals(Item6, other.Item6) && EqualityComparer<T7>.Default.Equals(Item7, other.Item7);

    public override int GetHashCode() => HashCode.Combine(Item1!, Item2!, Item3!, Item4!, Item5!, Item6!, Item7!);

    public static bool operator ==(RefTuple<T1, T2, T3, T4, T5, T6, T7> left, RefTuple<T1, T2, T3, T4, T5, T6, T7> right) => left.Equals(right);

    public static bool operator !=(RefTuple<T1, T2, T3, T4, T5, T6, T7> left, RefTuple<T1, T2, T3, T4, T5, T6, T7> right) => !left.Equals(right);
}

public readonly ref struct RefTuple<T1, T2, T3, T4, T5, T6, T7, T8>
#if NET9_0_OR_GREATER
    : IEquatable<RefTuple<T1, T2, T3, T4, T5, T6, T7, T8>>
#endif
{
#if !NET7_0_OR_GREATER
    // Ref fields require a .NET 7+ runtime (CS9064). A one-element Span<T> aliases the same storage and is available on every supported target.
    private readonly Span<T1> m_Item1;
    private readonly Span<T2> m_Item2;
    private readonly Span<T3> m_Item3;
    private readonly Span<T4> m_Item4;
    private readonly Span<T5> m_Item5;
    private readonly Span<T6> m_Item6;
    private readonly Span<T7> m_Item7;
    private readonly Span<T8> m_Item8;

    public ref T1 Item1 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item1);
    public ref T2 Item2 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item2);
    public ref T3 Item3 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item3);
    public ref T4 Item4 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item4);
    public ref T5 Item5 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item5);
    public ref T6 Item6 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item6);
    public ref T7 Item7 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item7);
    public ref T8 Item8 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item8);
#else
    public readonly ref T1 Item1;
    public readonly ref T2 Item2;
    public readonly ref T3 Item3;
    public readonly ref T4 Item4;
    public readonly ref T5 Item5;
    public readonly ref T6 Item6;
    public readonly ref T7 Item7;
    public readonly ref T8 Item8;
#endif

    public RefTuple(ref T1 item1, ref T2 item2, ref T3 item3, ref T4 item4, ref T5 item5, ref T6 item6, ref T7 item7, ref T8 item8)
    {
#if !NET7_0_OR_GREATER
        m_Item1 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item1, 1);
        m_Item2 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item2, 1);
        m_Item3 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item3, 1);
        m_Item4 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item4, 1);
        m_Item5 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item5, 1);
        m_Item6 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item6, 1);
        m_Item7 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item7, 1);
        m_Item8 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item8, 1);
#else
        Item1 = ref item1;
        Item2 = ref item2;
        Item3 = ref item3;
        Item4 = ref item4;
        Item5 = ref item5;
        Item6 = ref item6;
        Item7 = ref item7;
        Item8 = ref item8;
#endif
    }

    public override bool Equals(object? o) => false;

    public bool Equals(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8> other) => EqualityComparer<T1>.Default.Equals(Item1, other.Item1) && EqualityComparer<T2>.Default.Equals(Item2, other.Item2) && EqualityComparer<T3>.Default.Equals(Item3, other.Item3) && EqualityComparer<T4>.Default.Equals(Item4, other.Item4) && EqualityComparer<T5>.Default.Equals(Item5, other.Item5) && EqualityComparer<T6>.Default.Equals(Item6, other.Item6) && EqualityComparer<T7>.Default.Equals(Item7, other.Item7) &&
                                                                          EqualityComparer<T8>.Default.Equals(Item8, other.Item8);

    public override int GetHashCode() => HashCode.Combine(Item1!, Item2!, Item3!, Item4!, Item5!, Item6!, Item7!, Item8!);

    public static bool operator ==(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8> right) => left.Equals(right);

    public static bool operator !=(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8> right) => !left.Equals(right);
}

public readonly ref struct RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9>
#if NET9_0_OR_GREATER
    : IEquatable<RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9>>
#endif
{
#if !NET7_0_OR_GREATER
    // Ref fields require a .NET 7+ runtime (CS9064). A one-element Span<T> aliases the same storage and is available on every supported target.
    private readonly Span<T1> m_Item1;
    private readonly Span<T2> m_Item2;
    private readonly Span<T3> m_Item3;
    private readonly Span<T4> m_Item4;
    private readonly Span<T5> m_Item5;
    private readonly Span<T6> m_Item6;
    private readonly Span<T7> m_Item7;
    private readonly Span<T8> m_Item8;
    private readonly Span<T9> m_Item9;

    public ref T1 Item1 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item1);
    public ref T2 Item2 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item2);
    public ref T3 Item3 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item3);
    public ref T4 Item4 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item4);
    public ref T5 Item5 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item5);
    public ref T6 Item6 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item6);
    public ref T7 Item7 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item7);
    public ref T8 Item8 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item8);
    public ref T9 Item9 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item9);
#else
    public readonly ref T1 Item1;
    public readonly ref T2 Item2;
    public readonly ref T3 Item3;
    public readonly ref T4 Item4;
    public readonly ref T5 Item5;
    public readonly ref T6 Item6;
    public readonly ref T7 Item7;
    public readonly ref T8 Item8;
    public readonly ref T9 Item9;
#endif

    public RefTuple(ref T1 item1, ref T2 item2, ref T3 item3, ref T4 item4, ref T5 item5, ref T6 item6, ref T7 item7, ref T8 item8, ref T9 item9)
    {
#if !NET7_0_OR_GREATER
        m_Item1 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item1, 1);
        m_Item2 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item2, 1);
        m_Item3 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item3, 1);
        m_Item4 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item4, 1);
        m_Item5 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item5, 1);
        m_Item6 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item6, 1);
        m_Item7 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item7, 1);
        m_Item8 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item8, 1);
        m_Item9 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item9, 1);
#else
        Item1 = ref item1;
        Item2 = ref item2;
        Item3 = ref item3;
        Item4 = ref item4;
        Item5 = ref item5;
        Item6 = ref item6;
        Item7 = ref item7;
        Item8 = ref item8;
        Item9 = ref item9;
#endif
    }

    public override bool Equals(object? o) => false;

    public bool Equals(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9> other) => EqualityComparer<T1>.Default.Equals(Item1, other.Item1) && EqualityComparer<T2>.Default.Equals(Item2, other.Item2) && EqualityComparer<T3>.Default.Equals(Item3, other.Item3) && EqualityComparer<T4>.Default.Equals(Item4, other.Item4) && EqualityComparer<T5>.Default.Equals(Item5, other.Item5) && EqualityComparer<T6>.Default.Equals(Item6, other.Item6) && EqualityComparer<T7>.Default.Equals(Item7, other.Item7) &&
                                                                              EqualityComparer<T8>.Default.Equals(Item8, other.Item8) && EqualityComparer<T9>.Default.Equals(Item9, other.Item9);

    public override int GetHashCode() => HashCode.Combine(Item1!, Item2!, Item3!, Item4!, Item5!, Item6!, Item7!, Item8!) ^ HashCode.Combine(Item9!);

    public static bool operator ==(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9> right) => left.Equals(right);

    public static bool operator !=(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9> right) => !left.Equals(right);
}

public readonly ref struct RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>
#if NET9_0_OR_GREATER
    : IEquatable<RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>>
#endif
{
#if !NET7_0_OR_GREATER
    // Ref fields require a .NET 7+ runtime (CS9064). A one-element Span<T> aliases the same storage and is available on every supported target.
    private readonly Span<T1> m_Item1;
    private readonly Span<T2> m_Item2;
    private readonly Span<T3> m_Item3;
    private readonly Span<T4> m_Item4;
    private readonly Span<T5> m_Item5;
    private readonly Span<T6> m_Item6;
    private readonly Span<T7> m_Item7;
    private readonly Span<T8> m_Item8;
    private readonly Span<T9> m_Item9;
    private readonly Span<T10> m_Item10;

    public ref T1 Item1 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item1);
    public ref T2 Item2 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item2);
    public ref T3 Item3 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item3);
    public ref T4 Item4 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item4);
    public ref T5 Item5 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item5);
    public ref T6 Item6 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item6);
    public ref T7 Item7 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item7);
    public ref T8 Item8 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item8);
    public ref T9 Item9 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item9);
    public ref T10 Item10 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item10);
#else
    public readonly ref T1 Item1;
    public readonly ref T2 Item2;
    public readonly ref T3 Item3;
    public readonly ref T4 Item4;
    public readonly ref T5 Item5;
    public readonly ref T6 Item6;
    public readonly ref T7 Item7;
    public readonly ref T8 Item8;
    public readonly ref T9 Item9;
    public readonly ref T10 Item10;
#endif

    public RefTuple(ref T1 item1, ref T2 item2, ref T3 item3, ref T4 item4, ref T5 item5, ref T6 item6, ref T7 item7, ref T8 item8, ref T9 item9, ref T10 item10)
    {
#if !NET7_0_OR_GREATER
        m_Item1 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item1, 1);
        m_Item2 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item2, 1);
        m_Item3 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item3, 1);
        m_Item4 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item4, 1);
        m_Item5 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item5, 1);
        m_Item6 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item6, 1);
        m_Item7 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item7, 1);
        m_Item8 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item8, 1);
        m_Item9 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item9, 1);
        m_Item10 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item10, 1);
#else
        Item1 = ref item1;
        Item2 = ref item2;
        Item3 = ref item3;
        Item4 = ref item4;
        Item5 = ref item5;
        Item6 = ref item6;
        Item7 = ref item7;
        Item8 = ref item8;
        Item9 = ref item9;
        Item10 = ref item10;
#endif
    }

    public override bool Equals(object? o) => false;

    public bool Equals(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> other) => EqualityComparer<T1>.Default.Equals(Item1, other.Item1) && EqualityComparer<T2>.Default.Equals(Item2, other.Item2) && EqualityComparer<T3>.Default.Equals(Item3, other.Item3) && EqualityComparer<T4>.Default.Equals(Item4, other.Item4) && EqualityComparer<T5>.Default.Equals(Item5, other.Item5) && EqualityComparer<T6>.Default.Equals(Item6, other.Item6) && EqualityComparer<T7>.Default.Equals(Item7, other.Item7) &&
                                                                                   EqualityComparer<T8>.Default.Equals(Item8, other.Item8) && EqualityComparer<T9>.Default.Equals(Item9, other.Item9) && EqualityComparer<T10>.Default.Equals(Item10, other.Item10);

    public override int GetHashCode() => HashCode.Combine(Item1!, Item2!, Item3!, Item4!, Item5!, Item6!, Item7!, Item8!) ^ HashCode.Combine(Item9!, Item10!);

    public static bool operator ==(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> right) => left.Equals(right);

    public static bool operator !=(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> right) => !left.Equals(right);
}

public readonly ref struct RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11>
#if NET9_0_OR_GREATER
    : IEquatable<RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11>>
#endif
{
#if !NET7_0_OR_GREATER
    // Ref fields require a .NET 7+ runtime (CS9064). A one-element Span<T> aliases the same storage and is available on every supported target.
    private readonly Span<T1> m_Item1;
    private readonly Span<T2> m_Item2;
    private readonly Span<T3> m_Item3;
    private readonly Span<T4> m_Item4;
    private readonly Span<T5> m_Item5;
    private readonly Span<T6> m_Item6;
    private readonly Span<T7> m_Item7;
    private readonly Span<T8> m_Item8;
    private readonly Span<T9> m_Item9;
    private readonly Span<T10> m_Item10;
    private readonly Span<T11> m_Item11;

    public ref T1 Item1 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item1);
    public ref T2 Item2 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item2);
    public ref T3 Item3 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item3);
    public ref T4 Item4 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item4);
    public ref T5 Item5 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item5);
    public ref T6 Item6 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item6);
    public ref T7 Item7 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item7);
    public ref T8 Item8 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item8);
    public ref T9 Item9 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item9);
    public ref T10 Item10 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item10);
    public ref T11 Item11 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item11);
#else
    public readonly ref T1 Item1;
    public readonly ref T2 Item2;
    public readonly ref T3 Item3;
    public readonly ref T4 Item4;
    public readonly ref T5 Item5;
    public readonly ref T6 Item6;
    public readonly ref T7 Item7;
    public readonly ref T8 Item8;
    public readonly ref T9 Item9;
    public readonly ref T10 Item10;
    public readonly ref T11 Item11;
#endif

    public RefTuple(ref T1 item1, ref T2 item2, ref T3 item3, ref T4 item4, ref T5 item5, ref T6 item6, ref T7 item7, ref T8 item8, ref T9 item9, ref T10 item10, ref T11 item11)
    {
#if !NET7_0_OR_GREATER
        m_Item1 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item1, 1);
        m_Item2 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item2, 1);
        m_Item3 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item3, 1);
        m_Item4 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item4, 1);
        m_Item5 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item5, 1);
        m_Item6 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item6, 1);
        m_Item7 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item7, 1);
        m_Item8 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item8, 1);
        m_Item9 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item9, 1);
        m_Item10 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item10, 1);
        m_Item11 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item11, 1);
#else
        Item1 = ref item1;
        Item2 = ref item2;
        Item3 = ref item3;
        Item4 = ref item4;
        Item5 = ref item5;
        Item6 = ref item6;
        Item7 = ref item7;
        Item8 = ref item8;
        Item9 = ref item9;
        Item10 = ref item10;
        Item11 = ref item11;
#endif
    }

    public override bool Equals(object? o) => false;

    public bool Equals(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> other) => EqualityComparer<T1>.Default.Equals(Item1, other.Item1) && EqualityComparer<T2>.Default.Equals(Item2, other.Item2) && EqualityComparer<T3>.Default.Equals(Item3, other.Item3) && EqualityComparer<T4>.Default.Equals(Item4, other.Item4) && EqualityComparer<T5>.Default.Equals(Item5, other.Item5) && EqualityComparer<T6>.Default.Equals(Item6, other.Item6) && EqualityComparer<T7>.Default.Equals(Item7, other.Item7) &&
                                                                                        EqualityComparer<T8>.Default.Equals(Item8, other.Item8) && EqualityComparer<T9>.Default.Equals(Item9, other.Item9) && EqualityComparer<T10>.Default.Equals(Item10, other.Item10) && EqualityComparer<T11>.Default.Equals(Item11, other.Item11);

    public override int GetHashCode() => HashCode.Combine(Item1!, Item2!, Item3!, Item4!, Item5!, Item6!, Item7!, Item8!) ^ HashCode.Combine(Item9!, Item10!, Item11!);

    public static bool operator ==(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> right) => left.Equals(right);

    public static bool operator !=(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> right) => !left.Equals(right);
}

public readonly ref struct RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12>
#if NET9_0_OR_GREATER
    : IEquatable<RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12>>
#endif
{
#if !NET7_0_OR_GREATER
    // Ref fields require a .NET 7+ runtime (CS9064). A one-element Span<T> aliases the same storage and is available on every supported target.
    private readonly Span<T1> m_Item1;
    private readonly Span<T2> m_Item2;
    private readonly Span<T3> m_Item3;
    private readonly Span<T4> m_Item4;
    private readonly Span<T5> m_Item5;
    private readonly Span<T6> m_Item6;
    private readonly Span<T7> m_Item7;
    private readonly Span<T8> m_Item8;
    private readonly Span<T9> m_Item9;
    private readonly Span<T10> m_Item10;
    private readonly Span<T11> m_Item11;
    private readonly Span<T12> m_Item12;

    public ref T1 Item1 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item1);
    public ref T2 Item2 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item2);
    public ref T3 Item3 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item3);
    public ref T4 Item4 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item4);
    public ref T5 Item5 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item5);
    public ref T6 Item6 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item6);
    public ref T7 Item7 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item7);
    public ref T8 Item8 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item8);
    public ref T9 Item9 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item9);
    public ref T10 Item10 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item10);
    public ref T11 Item11 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item11);
    public ref T12 Item12 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item12);
#else
    public readonly ref T1 Item1;
    public readonly ref T2 Item2;
    public readonly ref T3 Item3;
    public readonly ref T4 Item4;
    public readonly ref T5 Item5;
    public readonly ref T6 Item6;
    public readonly ref T7 Item7;
    public readonly ref T8 Item8;
    public readonly ref T9 Item9;
    public readonly ref T10 Item10;
    public readonly ref T11 Item11;
    public readonly ref T12 Item12;
#endif

    public RefTuple(ref T1 item1, ref T2 item2, ref T3 item3, ref T4 item4, ref T5 item5, ref T6 item6, ref T7 item7, ref T8 item8, ref T9 item9, ref T10 item10, ref T11 item11, ref T12 item12)
    {
#if !NET7_0_OR_GREATER
        m_Item1 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item1, 1);
        m_Item2 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item2, 1);
        m_Item3 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item3, 1);
        m_Item4 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item4, 1);
        m_Item5 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item5, 1);
        m_Item6 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item6, 1);
        m_Item7 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item7, 1);
        m_Item8 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item8, 1);
        m_Item9 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item9, 1);
        m_Item10 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item10, 1);
        m_Item11 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item11, 1);
        m_Item12 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item12, 1);
#else
        Item1 = ref item1;
        Item2 = ref item2;
        Item3 = ref item3;
        Item4 = ref item4;
        Item5 = ref item5;
        Item6 = ref item6;
        Item7 = ref item7;
        Item8 = ref item8;
        Item9 = ref item9;
        Item10 = ref item10;
        Item11 = ref item11;
        Item12 = ref item12;
#endif
    }

    public override bool Equals(object? o) => false;

    public bool Equals(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> other) => EqualityComparer<T1>.Default.Equals(Item1, other.Item1) && EqualityComparer<T2>.Default.Equals(Item2, other.Item2) && EqualityComparer<T3>.Default.Equals(Item3, other.Item3) && EqualityComparer<T4>.Default.Equals(Item4, other.Item4) && EqualityComparer<T5>.Default.Equals(Item5, other.Item5) && EqualityComparer<T6>.Default.Equals(Item6, other.Item6) &&
                                                                                             EqualityComparer<T7>.Default.Equals(Item7, other.Item7) && EqualityComparer<T8>.Default.Equals(Item8, other.Item8) && EqualityComparer<T9>.Default.Equals(Item9, other.Item9) && EqualityComparer<T10>.Default.Equals(Item10, other.Item10) && EqualityComparer<T11>.Default.Equals(Item11, other.Item11) && EqualityComparer<T12>.Default.Equals(Item12, other.Item12);

    public override int GetHashCode() => HashCode.Combine(Item1!, Item2!, Item3!, Item4!, Item5!, Item6!, Item7!, Item8!) ^ HashCode.Combine(Item9!, Item10!, Item11!, Item12!);

    public static bool operator ==(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> right) => left.Equals(right);

    public static bool operator !=(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> right) => !left.Equals(right);
}

public readonly ref struct RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13>
#if NET9_0_OR_GREATER
    : IEquatable<RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13>>
#endif
{
#if !NET7_0_OR_GREATER
    // Ref fields require a .NET 7+ runtime (CS9064). A one-element Span<T> aliases the same storage and is available on every supported target.
    private readonly Span<T1> m_Item1;
    private readonly Span<T2> m_Item2;
    private readonly Span<T3> m_Item3;
    private readonly Span<T4> m_Item4;
    private readonly Span<T5> m_Item5;
    private readonly Span<T6> m_Item6;
    private readonly Span<T7> m_Item7;
    private readonly Span<T8> m_Item8;
    private readonly Span<T9> m_Item9;
    private readonly Span<T10> m_Item10;
    private readonly Span<T11> m_Item11;
    private readonly Span<T12> m_Item12;
    private readonly Span<T13> m_Item13;

    public ref T1 Item1 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item1);
    public ref T2 Item2 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item2);
    public ref T3 Item3 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item3);
    public ref T4 Item4 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item4);
    public ref T5 Item5 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item5);
    public ref T6 Item6 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item6);
    public ref T7 Item7 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item7);
    public ref T8 Item8 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item8);
    public ref T9 Item9 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item9);
    public ref T10 Item10 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item10);
    public ref T11 Item11 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item11);
    public ref T12 Item12 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item12);
    public ref T13 Item13 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item13);
#else
    public readonly ref T1 Item1;
    public readonly ref T2 Item2;
    public readonly ref T3 Item3;
    public readonly ref T4 Item4;
    public readonly ref T5 Item5;
    public readonly ref T6 Item6;
    public readonly ref T7 Item7;
    public readonly ref T8 Item8;
    public readonly ref T9 Item9;
    public readonly ref T10 Item10;
    public readonly ref T11 Item11;
    public readonly ref T12 Item12;
    public readonly ref T13 Item13;
#endif

    public RefTuple(ref T1 item1, ref T2 item2, ref T3 item3, ref T4 item4, ref T5 item5, ref T6 item6, ref T7 item7, ref T8 item8, ref T9 item9, ref T10 item10, ref T11 item11, ref T12 item12, ref T13 item13)
    {
#if !NET7_0_OR_GREATER
        m_Item1 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item1, 1);
        m_Item2 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item2, 1);
        m_Item3 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item3, 1);
        m_Item4 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item4, 1);
        m_Item5 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item5, 1);
        m_Item6 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item6, 1);
        m_Item7 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item7, 1);
        m_Item8 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item8, 1);
        m_Item9 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item9, 1);
        m_Item10 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item10, 1);
        m_Item11 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item11, 1);
        m_Item12 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item12, 1);
        m_Item13 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item13, 1);
#else
        Item1 = ref item1;
        Item2 = ref item2;
        Item3 = ref item3;
        Item4 = ref item4;
        Item5 = ref item5;
        Item6 = ref item6;
        Item7 = ref item7;
        Item8 = ref item8;
        Item9 = ref item9;
        Item10 = ref item10;
        Item11 = ref item11;
        Item12 = ref item12;
        Item13 = ref item13;
#endif
    }

    public override bool Equals(object? o) => false;

    public bool Equals(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13> other) => EqualityComparer<T1>.Default.Equals(Item1, other.Item1) && EqualityComparer<T2>.Default.Equals(Item2, other.Item2) && EqualityComparer<T3>.Default.Equals(Item3, other.Item3) && EqualityComparer<T4>.Default.Equals(Item4, other.Item4) && EqualityComparer<T5>.Default.Equals(Item5, other.Item5) && EqualityComparer<T6>.Default.Equals(Item6, other.Item6) &&
                                                                                                  EqualityComparer<T7>.Default.Equals(Item7, other.Item7) && EqualityComparer<T8>.Default.Equals(Item8, other.Item8) && EqualityComparer<T9>.Default.Equals(Item9, other.Item9) && EqualityComparer<T10>.Default.Equals(Item10, other.Item10) && EqualityComparer<T11>.Default.Equals(Item11, other.Item11) && EqualityComparer<T12>.Default.Equals(Item12, other.Item12) &&
                                                                                                  EqualityComparer<T13>.Default.Equals(Item13, other.Item13);

    public override int GetHashCode() => HashCode.Combine(Item1!, Item2!, Item3!, Item4!, Item5!, Item6!, Item7!, Item8!) ^ HashCode.Combine(Item9!, Item10!, Item11!, Item12!, Item13!);

    public static bool operator ==(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13> right) => left.Equals(right);

    public static bool operator !=(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13> right) => !left.Equals(right);
}

public readonly ref struct RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14>
#if NET9_0_OR_GREATER
    : IEquatable<RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14>>
#endif
{
#if !NET7_0_OR_GREATER
    // Ref fields require a .NET 7+ runtime (CS9064). A one-element Span<T> aliases the same storage and is available on every supported target.
    private readonly Span<T1> m_Item1;
    private readonly Span<T2> m_Item2;
    private readonly Span<T3> m_Item3;
    private readonly Span<T4> m_Item4;
    private readonly Span<T5> m_Item5;
    private readonly Span<T6> m_Item6;
    private readonly Span<T7> m_Item7;
    private readonly Span<T8> m_Item8;
    private readonly Span<T9> m_Item9;
    private readonly Span<T10> m_Item10;
    private readonly Span<T11> m_Item11;
    private readonly Span<T12> m_Item12;
    private readonly Span<T13> m_Item13;
    private readonly Span<T14> m_Item14;

    public ref T1 Item1 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item1);
    public ref T2 Item2 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item2);
    public ref T3 Item3 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item3);
    public ref T4 Item4 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item4);
    public ref T5 Item5 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item5);
    public ref T6 Item6 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item6);
    public ref T7 Item7 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item7);
    public ref T8 Item8 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item8);
    public ref T9 Item9 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item9);
    public ref T10 Item10 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item10);
    public ref T11 Item11 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item11);
    public ref T12 Item12 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item12);
    public ref T13 Item13 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item13);
    public ref T14 Item14 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item14);
#else
    public readonly ref T1 Item1;
    public readonly ref T2 Item2;
    public readonly ref T3 Item3;
    public readonly ref T4 Item4;
    public readonly ref T5 Item5;
    public readonly ref T6 Item6;
    public readonly ref T7 Item7;
    public readonly ref T8 Item8;
    public readonly ref T9 Item9;
    public readonly ref T10 Item10;
    public readonly ref T11 Item11;
    public readonly ref T12 Item12;
    public readonly ref T13 Item13;
    public readonly ref T14 Item14;
#endif

    public RefTuple(ref T1 item1, ref T2 item2, ref T3 item3, ref T4 item4, ref T5 item5, ref T6 item6, ref T7 item7, ref T8 item8, ref T9 item9, ref T10 item10, ref T11 item11, ref T12 item12, ref T13 item13, ref T14 item14)
    {
#if !NET7_0_OR_GREATER
        m_Item1 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item1, 1);
        m_Item2 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item2, 1);
        m_Item3 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item3, 1);
        m_Item4 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item4, 1);
        m_Item5 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item5, 1);
        m_Item6 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item6, 1);
        m_Item7 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item7, 1);
        m_Item8 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item8, 1);
        m_Item9 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item9, 1);
        m_Item10 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item10, 1);
        m_Item11 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item11, 1);
        m_Item12 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item12, 1);
        m_Item13 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item13, 1);
        m_Item14 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item14, 1);
#else
        Item1 = ref item1;
        Item2 = ref item2;
        Item3 = ref item3;
        Item4 = ref item4;
        Item5 = ref item5;
        Item6 = ref item6;
        Item7 = ref item7;
        Item8 = ref item8;
        Item9 = ref item9;
        Item10 = ref item10;
        Item11 = ref item11;
        Item12 = ref item12;
        Item13 = ref item13;
        Item14 = ref item14;
#endif
    }

    public override bool Equals(object? o) => false;

    public bool Equals(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14> other) => EqualityComparer<T1>.Default.Equals(Item1, other.Item1) && EqualityComparer<T2>.Default.Equals(Item2, other.Item2) && EqualityComparer<T3>.Default.Equals(Item3, other.Item3) && EqualityComparer<T4>.Default.Equals(Item4, other.Item4) && EqualityComparer<T5>.Default.Equals(Item5, other.Item5) && EqualityComparer<T6>.Default.Equals(Item6, other.Item6) &&
                                                                                                       EqualityComparer<T7>.Default.Equals(Item7, other.Item7) && EqualityComparer<T8>.Default.Equals(Item8, other.Item8) && EqualityComparer<T9>.Default.Equals(Item9, other.Item9) && EqualityComparer<T10>.Default.Equals(Item10, other.Item10) && EqualityComparer<T11>.Default.Equals(Item11, other.Item11) && EqualityComparer<T12>.Default.Equals(Item12, other.Item12) &&
                                                                                                       EqualityComparer<T13>.Default.Equals(Item13, other.Item13) && EqualityComparer<T14>.Default.Equals(Item14, other.Item14);

    public override int GetHashCode() => HashCode.Combine(Item1!, Item2!, Item3!, Item4!, Item5!, Item6!, Item7!, Item8!) ^ HashCode.Combine(Item9!, Item10!, Item11!, Item12!, Item13!, Item14!);

    public static bool operator ==(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14> right) => left.Equals(right);

    public static bool operator !=(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14> right) => !left.Equals(right);
}

public readonly ref struct RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15>
#if NET9_0_OR_GREATER
    : IEquatable<RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15>>
#endif
{
#if !NET7_0_OR_GREATER
    // Ref fields require a .NET 7+ runtime (CS9064). A one-element Span<T> aliases the same storage and is available on every supported target.
    private readonly Span<T1> m_Item1;
    private readonly Span<T2> m_Item2;
    private readonly Span<T3> m_Item3;
    private readonly Span<T4> m_Item4;
    private readonly Span<T5> m_Item5;
    private readonly Span<T6> m_Item6;
    private readonly Span<T7> m_Item7;
    private readonly Span<T8> m_Item8;
    private readonly Span<T9> m_Item9;
    private readonly Span<T10> m_Item10;
    private readonly Span<T11> m_Item11;
    private readonly Span<T12> m_Item12;
    private readonly Span<T13> m_Item13;
    private readonly Span<T14> m_Item14;
    private readonly Span<T15> m_Item15;

    public ref T1 Item1 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item1);
    public ref T2 Item2 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item2);
    public ref T3 Item3 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item3);
    public ref T4 Item4 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item4);
    public ref T5 Item5 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item5);
    public ref T6 Item6 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item6);
    public ref T7 Item7 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item7);
    public ref T8 Item8 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item8);
    public ref T9 Item9 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item9);
    public ref T10 Item10 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item10);
    public ref T11 Item11 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item11);
    public ref T12 Item12 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item12);
    public ref T13 Item13 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item13);
    public ref T14 Item14 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item14);
    public ref T15 Item15 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item15);
#else
    public readonly ref T1 Item1;
    public readonly ref T2 Item2;
    public readonly ref T3 Item3;
    public readonly ref T4 Item4;
    public readonly ref T5 Item5;
    public readonly ref T6 Item6;
    public readonly ref T7 Item7;
    public readonly ref T8 Item8;
    public readonly ref T9 Item9;
    public readonly ref T10 Item10;
    public readonly ref T11 Item11;
    public readonly ref T12 Item12;
    public readonly ref T13 Item13;
    public readonly ref T14 Item14;
    public readonly ref T15 Item15;
#endif

    public RefTuple(ref T1 item1, ref T2 item2, ref T3 item3, ref T4 item4, ref T5 item5, ref T6 item6, ref T7 item7, ref T8 item8, ref T9 item9, ref T10 item10, ref T11 item11, ref T12 item12, ref T13 item13, ref T14 item14, ref T15 item15)
    {
#if !NET7_0_OR_GREATER
        m_Item1 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item1, 1);
        m_Item2 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item2, 1);
        m_Item3 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item3, 1);
        m_Item4 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item4, 1);
        m_Item5 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item5, 1);
        m_Item6 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item6, 1);
        m_Item7 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item7, 1);
        m_Item8 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item8, 1);
        m_Item9 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item9, 1);
        m_Item10 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item10, 1);
        m_Item11 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item11, 1);
        m_Item12 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item12, 1);
        m_Item13 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item13, 1);
        m_Item14 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item14, 1);
        m_Item15 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item15, 1);
#else
        Item1 = ref item1;
        Item2 = ref item2;
        Item3 = ref item3;
        Item4 = ref item4;
        Item5 = ref item5;
        Item6 = ref item6;
        Item7 = ref item7;
        Item8 = ref item8;
        Item9 = ref item9;
        Item10 = ref item10;
        Item11 = ref item11;
        Item12 = ref item12;
        Item13 = ref item13;
        Item14 = ref item14;
        Item15 = ref item15;
#endif
    }

    public override bool Equals(object? o) => false;

    public bool Equals(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15> other) => EqualityComparer<T1>.Default.Equals(Item1, other.Item1) && EqualityComparer<T2>.Default.Equals(Item2, other.Item2) && EqualityComparer<T3>.Default.Equals(Item3, other.Item3) && EqualityComparer<T4>.Default.Equals(Item4, other.Item4) && EqualityComparer<T5>.Default.Equals(Item5, other.Item5) && EqualityComparer<T6>.Default.Equals(Item6, other.Item6) &&
                                                                                                            EqualityComparer<T7>.Default.Equals(Item7, other.Item7) && EqualityComparer<T8>.Default.Equals(Item8, other.Item8) && EqualityComparer<T9>.Default.Equals(Item9, other.Item9) && EqualityComparer<T10>.Default.Equals(Item10, other.Item10) && EqualityComparer<T11>.Default.Equals(Item11, other.Item11) && EqualityComparer<T12>.Default.Equals(Item12, other.Item12) &&
                                                                                                            EqualityComparer<T13>.Default.Equals(Item13, other.Item13) && EqualityComparer<T14>.Default.Equals(Item14, other.Item14) && EqualityComparer<T15>.Default.Equals(Item15, other.Item15);

    public override int GetHashCode() => HashCode.Combine(Item1!, Item2!, Item3!, Item4!, Item5!, Item6!, Item7!, Item8!) ^ HashCode.Combine(Item9!, Item10!, Item11!, Item12!, Item13!, Item14!, Item15!);

    public static bool operator ==(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15> right) => left.Equals(right);

    public static bool operator !=(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15> right) => !left.Equals(right);
}

public readonly ref struct RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16>
#if NET9_0_OR_GREATER
    : IEquatable<RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16>>
#endif
{
#if !NET7_0_OR_GREATER
    // Ref fields require a .NET 7+ runtime (CS9064). A one-element Span<T> aliases the same storage and is available on every supported target.
    private readonly Span<T1> m_Item1;
    private readonly Span<T2> m_Item2;
    private readonly Span<T3> m_Item3;
    private readonly Span<T4> m_Item4;
    private readonly Span<T5> m_Item5;
    private readonly Span<T6> m_Item6;
    private readonly Span<T7> m_Item7;
    private readonly Span<T8> m_Item8;
    private readonly Span<T9> m_Item9;
    private readonly Span<T10> m_Item10;
    private readonly Span<T11> m_Item11;
    private readonly Span<T12> m_Item12;
    private readonly Span<T13> m_Item13;
    private readonly Span<T14> m_Item14;
    private readonly Span<T15> m_Item15;
    private readonly Span<T16> m_Item16;

    public ref T1 Item1 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item1);
    public ref T2 Item2 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item2);
    public ref T3 Item3 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item3);
    public ref T4 Item4 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item4);
    public ref T5 Item5 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item5);
    public ref T6 Item6 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item6);
    public ref T7 Item7 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item7);
    public ref T8 Item8 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item8);
    public ref T9 Item9 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item9);
    public ref T10 Item10 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item10);
    public ref T11 Item11 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item11);
    public ref T12 Item12 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item12);
    public ref T13 Item13 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item13);
    public ref T14 Item14 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item14);
    public ref T15 Item15 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item15);
    public ref T16 Item16 => ref System.Runtime.InteropServices.MemoryMarshal.GetReference(m_Item16);
#else
    public readonly ref T1 Item1;
    public readonly ref T2 Item2;
    public readonly ref T3 Item3;
    public readonly ref T4 Item4;
    public readonly ref T5 Item5;
    public readonly ref T6 Item6;
    public readonly ref T7 Item7;
    public readonly ref T8 Item8;
    public readonly ref T9 Item9;
    public readonly ref T10 Item10;
    public readonly ref T11 Item11;
    public readonly ref T12 Item12;
    public readonly ref T13 Item13;
    public readonly ref T14 Item14;
    public readonly ref T15 Item15;
    public readonly ref T16 Item16;
#endif

    public RefTuple(ref T1 item1, ref T2 item2, ref T3 item3, ref T4 item4, ref T5 item5, ref T6 item6, ref T7 item7, ref T8 item8, ref T9 item9, ref T10 item10, ref T11 item11, ref T12 item12, ref T13 item13, ref T14 item14, ref T15 item15, ref T16 item16)
    {
#if !NET7_0_OR_GREATER
        m_Item1 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item1, 1);
        m_Item2 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item2, 1);
        m_Item3 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item3, 1);
        m_Item4 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item4, 1);
        m_Item5 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item5, 1);
        m_Item6 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item6, 1);
        m_Item7 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item7, 1);
        m_Item8 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item8, 1);
        m_Item9 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item9, 1);
        m_Item10 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item10, 1);
        m_Item11 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item11, 1);
        m_Item12 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item12, 1);
        m_Item13 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item13, 1);
        m_Item14 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item14, 1);
        m_Item15 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item15, 1);
        m_Item16 = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref item16, 1);
#else
        Item1 = ref item1;
        Item2 = ref item2;
        Item3 = ref item3;
        Item4 = ref item4;
        Item5 = ref item5;
        Item6 = ref item6;
        Item7 = ref item7;
        Item8 = ref item8;
        Item9 = ref item9;
        Item10 = ref item10;
        Item11 = ref item11;
        Item12 = ref item12;
        Item13 = ref item13;
        Item14 = ref item14;
        Item15 = ref item15;
        Item16 = ref item16;
#endif
    }

    public override bool Equals(object? o) => false;

    public bool Equals(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16> other) => EqualityComparer<T1>.Default.Equals(Item1, other.Item1) && EqualityComparer<T2>.Default.Equals(Item2, other.Item2) && EqualityComparer<T3>.Default.Equals(Item3, other.Item3) && EqualityComparer<T4>.Default.Equals(Item4, other.Item4) && EqualityComparer<T5>.Default.Equals(Item5, other.Item5) && EqualityComparer<T6>.Default.Equals(Item6, other.Item6) &&
                                                                                                                 EqualityComparer<T7>.Default.Equals(Item7, other.Item7) && EqualityComparer<T8>.Default.Equals(Item8, other.Item8) && EqualityComparer<T9>.Default.Equals(Item9, other.Item9) && EqualityComparer<T10>.Default.Equals(Item10, other.Item10) && EqualityComparer<T11>.Default.Equals(Item11, other.Item11) && EqualityComparer<T12>.Default.Equals(Item12, other.Item12) &&
                                                                                                                 EqualityComparer<T13>.Default.Equals(Item13, other.Item13) && EqualityComparer<T14>.Default.Equals(Item14, other.Item14) && EqualityComparer<T15>.Default.Equals(Item15, other.Item15) && EqualityComparer<T16>.Default.Equals(Item16, other.Item16);

    public override int GetHashCode() => HashCode.Combine(Item1!, Item2!, Item3!, Item4!, Item5!, Item6!, Item7!, Item8!) ^ HashCode.Combine(Item9!, Item10!, Item11!, Item12!, Item13!, Item14!, Item15!, Item16!);

    public static bool operator ==(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16> right) => left.Equals(right);

    public static bool operator !=(RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16> left, RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16> right) => !left.Equals(right);
}