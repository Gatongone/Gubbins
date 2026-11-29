using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Unity.Burst;
using Unity.Mathematics;

namespace Gubbins.Span
{
    /// <summary>
    /// Burst-compiled integer span operation.
    /// </summary>
    [BurstCompile]
    internal unsafe class BurstIntOperation : ISpanNumberOperation<int>, ISpanShift<int>, ISpanEquals<int>, ISpanCompare<int>
    {
        /// <inheritdoc/>
        public bool Supported => BurstCompiler.IsEnabled;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ShiftLeft(Span<int> src, int count, Span<int> result)
        {
            fixed (int* pSrc = src, pResult = result)
                BurstShiftLeft(pSrc, count, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ShiftRight(Span<int> src, int count, Span<int> result)
        {
            fixed (int* pSrc = src, pResult = result)
                BurstShiftRight(pSrc, count, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(Span<int> src, int operand, Span<int> result)
        {
            fixed (int* pSrc = src, pResult = result)
                BurstAdd(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Subtract(Span<int> src, int operand, Span<int> result)
        {
            fixed (int* pSrc = src, pResult = result)
                BurstSubtract(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Multiply(Span<int> src, int operand, Span<int> result)
        {
            fixed (int* pSrc = src, pResult = result)
                BurstMultiply(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Divide(Span<int> src, int operand, Span<int> result)
        {
            fixed (int* pSrc = src, pResult = result)
                BurstDivide(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Modulo(Span<int> src, int operand, Span<int> result)
        {
            fixed (int* pSrc = src, pResult = result)
                BurstModulo(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Max(Span<int> left, Span<int> right, Span<int> result)
        {
            fixed (int* pLeft = left, pRight = right, pResult = result)
                BurstMax(pLeft, pRight, pResult, left.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Min(Span<int> left, Span<int> right, Span<int> result)
        {
            fixed (int* pLeft = left, pRight = right, pResult = result)
                BurstMin(pLeft, pRight, pResult, left.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetMax(Span<int> src)
        {
            fixed (int* pSrc = src)
                return BurstGetMax(pSrc, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetMin(Span<int> src)
        {
            fixed (int* pSrc = src)
                return BurstGetMin(pSrc, src.Length);
        }

        [BurstCompile]
        private static void BurstAdd(in int* src, int operand, int* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] + operand;
            }
        }

        [BurstCompile]
        private static void BurstSubtract(in int* src, int operand, int* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] - operand;
            }
        }

        [BurstCompile]
        private static void BurstMultiply(in int* src, int operand, int* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] * operand;
            }
        }

        [BurstCompile]
        private static void BurstDivide(in int* src, int operand, int* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] / operand;
            }
        }

        [BurstCompile]
        private static void BurstModulo(in int* src, int operand, int* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] % operand;
            }
        }

        [BurstCompile]
        public static void BurstMax(in int* left, in int* right, int* result, int length)
        {
            for (var index = 0; index < length; index++)
            {
                var l = left[index];
                var r = right[index];
                result[index] = math.max(l, r);
            }
        }

        [BurstCompile]
        private static int BurstGetMax(in int* src, int length)
        {
            var max = src[0];
            for (var index = 0; index < length; index++)
            {
                var cur = src[index];
                max = math.max(max, cur);
            }

            return max;
        }

        [BurstCompile]
        private static void BurstMin(in int* left, in int* right, int* result, int length)
        {
            for (var index = 1; index < length; index++)
            {
                var l = left[index];
                var r = right[index];
                result[index] = math.min(l, r);
            }
        }

        [BurstCompile]
        private static int BurstGetMin(in int* src, int length)
        {
            var min = src[0];
            for (var index = 1; index < length; index++)
            {
                var cur = src[index];
                min = math.min(min, cur);
            }

            return min;
        }

        [BurstCompile]
        private static void BurstShiftLeft(in int* src, int count, int* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] << count;
            }
        }

        [BurstCompile]
        private static void BurstShiftRight(in int* src, int count, int* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] >> count;
            }
        }

        /// <inheritdoc/>
        public void AddMasked(Span<int> src, int operand, Span<int> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] + operand;
                }
            }
        }

        /// <inheritdoc/>
        public void SubtractMasked(Span<int> src, int operand, Span<int> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] - operand;
                }
            }
        }

        /// <inheritdoc/>
        public void MultiplyMasked(Span<int> src, int operand, Span<int> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] * operand;
                }
            }
        }

        /// <inheritdoc/>
        public void DivideMasked(Span<int> src, int operand, Span<int> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] / operand;
                }
            }
        }

        /// <inheritdoc/>
        public void ModuloMasked(Span<int> src, int operand, Span<int> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] % operand;
                }
            }
        }

        /// <inheritdoc/>
        public void MaxMasked(Span<int> left, Span<int> right, Span<int> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < left.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = left[i] > right[i] ? left[i] : right[i];
                }
            }
        }

        /// <inheritdoc/>
        public void MinMasked(Span<int> left, Span<int> right, Span<int> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < left.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = left[i] < right[i] ? left[i] : right[i];
                }
            }
        }

        /// <inheritdoc/>
        public void ShiftLeftMasked(Span<int> src, int count, Span<int> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] << count;
                }
            }
        }

        /// <inheritdoc/>
        public void ShiftRightMasked(Span<int> src, int count, Span<int> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] >> count;
                }
            }
        }


        private static readonly SimdNumberOperation<int> comparison = new();

        /// <inheritdoc/>
        public bool EqualsAll(ReadOnlySpan<int> left, ReadOnlySpan<int> right) => comparison.EqualsAll(left, right);

        /// <inheritdoc/>
        public bool EqualsAny(ReadOnlySpan<int> left, ReadOnlySpan<int> right) => comparison.EqualsAny(left, right);

        /// <inheritdoc/>
        public int Compare(ReadOnlySpan<int> left, ReadOnlySpan<int> right) => comparison.Compare(left, right);

        /// <inheritdoc/>
        public void Compare(Span<int> left, Span<int> right, Span<int> result) => comparison.Compare(left, right, result);

        /// <inheritdoc/>
        public void Equals(Span<int> left, Span<int> right, Span<bool> result) => comparison.Equals(left, right, result);

        /// <inheritdoc/>
        public void NotEquals(Span<int> left, Span<int> right, Span<bool> result) => comparison.NotEquals(left, right, result);

        /// <inheritdoc/>
        public void GreaterThan(Span<int> left, Span<int> right, Span<bool> result) => comparison.GreaterThan(left, right, result);

        /// <inheritdoc/>
        public void GreaterThanOrEquals(Span<int> left, Span<int> right, Span<bool> result) => comparison.GreaterThanOrEquals(left, right, result);

        /// <inheritdoc/>
        public void LessThan(Span<int> left, Span<int> right, Span<bool> result) => comparison.LessThan(left, right, result);

        /// <inheritdoc/>
        public void LessThanOrEquals(Span<int> left, Span<int> right, Span<bool> result) => comparison.LessThanOrEquals(left, right, result);
    }

    /// <summary>
    /// Burst-compiled unsigned integer span operation.
    /// </summary>
    [BurstCompile]
    internal unsafe class BurstUintOperation : ISpanNumberOperation<uint>, ISpanShift<uint>, ISpanEquals<uint>, ISpanCompare<uint>
    {
        /// <inheritdoc/>
        public bool Supported => BurstCompiler.IsEnabled;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ShiftLeft(Span<uint> src, int count, Span<uint> result)
        {
            fixed (uint* pSrc = src, pResult = result)
                BurstShiftLeft(pSrc, count, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ShiftRight(Span<uint> src, int count, Span<uint> result)
        {
            fixed (uint* pSrc = src, pResult = result)
                BurstShiftRight(pSrc, count, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(Span<uint> src, uint operand, Span<uint> result)
        {
            fixed (uint* pSrc = src, pResult = result)
                BurstAdd(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Subtract(Span<uint> src, uint operand, Span<uint> result)
        {
            fixed (uint* pSrc = src, pResult = result)
                BurstSubtract(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Multiply(Span<uint> src, uint operand, Span<uint> result)
        {
            fixed (uint* pSrc = src, pResult = result)
                BurstMultiply(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Divide(Span<uint> src, uint operand, Span<uint> result)
        {
            fixed (uint* pSrc = src, pResult = result)
                BurstDivide(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Modulo(Span<uint> src, uint operand, Span<uint> result)
        {
            fixed (uint* pSrc = src, pResult = result)
                BurstModulo(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Max(Span<uint> left, Span<uint> right, Span<uint> result)
        {
            fixed (uint* pLeft = left, pRight = right, pResult = result)
                BurstMax(pLeft, pRight, pResult, left.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Min(Span<uint> left, Span<uint> right, Span<uint> result)
        {
            fixed (uint* pLeft = left, pRight = right, pResult = result)
                BurstMin(pLeft, pRight, pResult, left.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint GetMax(Span<uint> src)
        {
            fixed (uint* pSrc = src)
                return BurstGetMax(pSrc, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint GetMin(Span<uint> src)
        {
            fixed (uint* pSrc = src)
                return BurstGetMin(pSrc, src.Length);
        }

        [BurstCompile]
        private static void BurstAdd(in uint* src, uint operand, uint* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] + operand;
            }
        }

        [BurstCompile]
        private static void BurstSubtract(in uint* src, uint operand, uint* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] - operand;
            }
        }

        [BurstCompile]
        private static void BurstMultiply(in uint* src, uint operand, uint* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] * operand;
            }
        }

        [BurstCompile]
        private static void BurstDivide(in uint* src, uint operand, uint* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] / operand;
            }
        }

        [BurstCompile]
        private static void BurstModulo(in uint* src, uint operand, uint* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] % operand;
            }
        }

        [BurstCompile]
        public static void BurstMax(in uint* left, in uint* right, uint* result, int length)
        {
            for (var index = 0; index < length; index++)
            {
                var l = left[index];
                var r = right[index];
                result[index] = math.max(l, r);
            }
        }

        [BurstCompile]
        private static uint BurstGetMax(in uint* src, int length)
        {
            var max = src[0];
            for (var index = 0; index < length; index++)
            {
                var cur = src[index];
                max = math.max(max, cur);
            }

            return max;
        }

        [BurstCompile]
        private static void BurstMin(in uint* left, in uint* right, uint* result, int length)
        {
            for (var index = 1; index < length; index++)
            {
                var l = left[index];
                var r = right[index];
                result[index] = math.min(l, r);
            }
        }

        [BurstCompile]
        private static uint BurstGetMin(in uint* src, int length)
        {
            var min = src[0];
            for (var index = 1; index < length; index++)
            {
                var cur = src[index];
                min = math.min(min, cur);
            }

            return min;
        }

        [BurstCompile]
        private static void BurstShiftLeft(in uint* src, int count, uint* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] << count;
            }
        }

        [BurstCompile]
        private static void BurstShiftRight(in uint* src, int count, uint* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] >> count;
            }
        }

        /// <inheritdoc/>
        public void AddMasked(Span<uint> src, uint operand, Span<uint> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] + operand;
                }
            }
        }

        /// <inheritdoc/>
        public void SubtractMasked(Span<uint> src, uint operand, Span<uint> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] - operand;
                }
            }
        }

        /// <inheritdoc/>
        public void MultiplyMasked(Span<uint> src, uint operand, Span<uint> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] * operand;
                }
            }
        }

        /// <inheritdoc/>
        public void DivideMasked(Span<uint> src, uint operand, Span<uint> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] / operand;
                }
            }
        }

        /// <inheritdoc/>
        public void ModuloMasked(Span<uint> src, uint operand, Span<uint> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] % operand;
                }
            }
        }

        /// <inheritdoc/>
        public void MaxMasked(Span<uint> left, Span<uint> right, Span<uint> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < left.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = left[i] > right[i] ? left[i] : right[i];
                }
            }
        }

        /// <inheritdoc/>
        public void MinMasked(Span<uint> left, Span<uint> right, Span<uint> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < left.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = left[i] < right[i] ? left[i] : right[i];
                }
            }
        }

        /// <inheritdoc/>
        public void ShiftLeftMasked(Span<uint> src, int count, Span<uint> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] << count;
                }
            }
        }

        /// <inheritdoc/>
        public void ShiftRightMasked(Span<uint> src, int count, Span<uint> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] >> count;
                }
            }
        }


        private static readonly SimdNumberOperation<uint> comparison = new();

        /// <inheritdoc/>
        public bool EqualsAll(ReadOnlySpan<uint> left, ReadOnlySpan<uint> right) => comparison.EqualsAll(left, right);

        /// <inheritdoc/>
        public bool EqualsAny(ReadOnlySpan<uint> left, ReadOnlySpan<uint> right) => comparison.EqualsAny(left, right);

        /// <inheritdoc/>
        public int Compare(ReadOnlySpan<uint> left, ReadOnlySpan<uint> right) => comparison.Compare(left, right);

        /// <inheritdoc/>
        public void Compare(Span<uint> left, Span<uint> right, Span<int> result) => comparison.Compare(left, right, result);

        /// <inheritdoc/>
        public void Equals(Span<uint> left, Span<uint> right, Span<bool> result) => comparison.Equals(left, right, result);

        /// <inheritdoc/>
        public void NotEquals(Span<uint> left, Span<uint> right, Span<bool> result) => comparison.NotEquals(left, right, result);

        /// <inheritdoc/>
        public void GreaterThan(Span<uint> left, Span<uint> right, Span<bool> result) => comparison.GreaterThan(left, right, result);

        /// <inheritdoc/>
        public void GreaterThanOrEquals(Span<uint> left, Span<uint> right, Span<bool> result) => comparison.GreaterThanOrEquals(left, right, result);

        /// <inheritdoc/>
        public void LessThan(Span<uint> left, Span<uint> right, Span<bool> result) => comparison.LessThan(left, right, result);

        /// <inheritdoc/>
        public void LessThanOrEquals(Span<uint> left, Span<uint> right, Span<bool> result) => comparison.LessThanOrEquals(left, right, result);
    }

    /// <summary>
    /// Burst-compiled long integer span operation.
    /// </summary>
    [BurstCompile]
    internal unsafe class BurstLongOperation : ISpanNumberOperation<long>, ISpanShift<long>, ISpanEquals<long>, ISpanCompare<long>
    {
        /// <inheritdoc/>
        public bool Supported => BurstCompiler.IsEnabled;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ShiftLeft(Span<long> src, int count, Span<long> result)
        {
            fixed (long* pSrc = src, pResult = result)
                BurstShiftLeft(pSrc, count, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ShiftRight(Span<long> src, int count, Span<long> result)
        {
            fixed (long* pSrc = src, pResult = result)
                BurstShiftRight(pSrc, count, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(Span<long> src, long operand, Span<long> result)
        {
            fixed (long* pSrc = src, pResult = result)
                BurstAdd(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Subtract(Span<long> src, long operand, Span<long> result)
        {
            fixed (long* pSrc = src, pResult = result)
                BurstSubtract(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Multiply(Span<long> src, long operand, Span<long> result)
        {
            fixed (long* pSrc = src, pResult = result)
                BurstMultiply(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Divide(Span<long> src, long operand, Span<long> result)
        {
            fixed (long* pSrc = src, pResult = result)
                BurstDivide(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Modulo(Span<long> src, long operand, Span<long> result)
        {
            fixed (long* pSrc = src, pResult = result)
                BurstModulo(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Max(Span<long> left, Span<long> right, Span<long> result)
        {
            fixed (long* pLeft = left, pRight = right, pResult = result)
                BurstMax(pLeft, pRight, pResult, left.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Min(Span<long> left, Span<long> right, Span<long> result)
        {
            fixed (long* pLeft = left, pRight = right, pResult = result)
                BurstMin(pLeft, pRight, pResult, left.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long GetMax(Span<long> src)
        {
            fixed (long* pSrc = src)
                return BurstGetMax(pSrc, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long GetMin(Span<long> src)
        {
            fixed (long* pSrc = src)
                return BurstGetMin(pSrc, src.Length);
        }

        [BurstCompile]
        private static void BurstAdd(in long* src, long operand, long* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] + operand;
            }
        }

        [BurstCompile]
        private static void BurstSubtract(in long* src, long operand, long* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] - operand;
            }
        }

        [BurstCompile]
        private static void BurstMultiply(in long* src, long operand, long* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] * operand;
            }
        }

        [BurstCompile]
        private static void BurstDivide(in long* src, long operand, long* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] / operand;
            }
        }

        [BurstCompile]
        private static void BurstModulo(in long* src, long operand, long* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] % operand;
            }
        }

        [BurstCompile]
        public static void BurstMax(in long* left, in long* right, long* result, int length)
        {
            for (var index = 0; index < length; index++)
            {
                var l = left[index];
                var r = right[index];
                result[index] = math.max(l, r);
            }
        }

        [BurstCompile]
        private static long BurstGetMax(in long* src, int length)
        {
            var max = src[0];
            for (var index = 0; index < length; index++)
            {
                var cur = src[index];
                max = math.max(max, cur);
            }

            return max;
        }

        [BurstCompile]
        private static void BurstMin(in long* left, in long* right, long* result, int length)
        {
            for (var index = 1; index < length; index++)
            {
                var l = left[index];
                var r = right[index];
                result[index] = math.min(l, r);
            }
        }

        [BurstCompile]
        private static long BurstGetMin(in long* src, int length)
        {
            var min = src[0];
            for (var index = 1; index < length; index++)
            {
                var cur = src[index];
                min = math.min(min, cur);
            }

            return min;
        }

        [BurstCompile]
        private static void BurstShiftLeft(in long* src, int count, long* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] << count;
            }
        }

        [BurstCompile]
        private static void BurstShiftRight(in long* src, int count, long* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] >> count;
            }
        }

        /// <inheritdoc/>
        public void AddMasked(Span<long> src, long operand, Span<long> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] + operand;
                }
            }
        }

        /// <inheritdoc/>
        public void SubtractMasked(Span<long> src, long operand, Span<long> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] - operand;
                }
            }
        }

        /// <inheritdoc/>
        public void MultiplyMasked(Span<long> src, long operand, Span<long> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] * operand;
                }
            }
        }

        /// <inheritdoc/>
        public void DivideMasked(Span<long> src, long operand, Span<long> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] / operand;
                }
            }
        }

        /// <inheritdoc/>
        public void ModuloMasked(Span<long> src, long operand, Span<long> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] % operand;
                }
            }
        }

        /// <inheritdoc/>
        public void MaxMasked(Span<long> left, Span<long> right, Span<long> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < left.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = left[i] > right[i] ? left[i] : right[i];
                }
            }
        }

        /// <inheritdoc/>
        public void MinMasked(Span<long> left, Span<long> right, Span<long> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < left.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = left[i] < right[i] ? left[i] : right[i];
                }
            }
        }

        /// <inheritdoc/>
        public void ShiftLeftMasked(Span<long> src, int count, Span<long> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] << count;
                }
            }
        }

        /// <inheritdoc/>
        public void ShiftRightMasked(Span<long> src, int count, Span<long> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] >> count;
                }
            }
        }


        private static readonly SimdNumberOperation<long> comparison = new();

        /// <inheritdoc/>
        public bool EqualsAll(ReadOnlySpan<long> left, ReadOnlySpan<long> right) => comparison.EqualsAll(left, right);

        /// <inheritdoc/>
        public bool EqualsAny(ReadOnlySpan<long> left, ReadOnlySpan<long> right) => comparison.EqualsAny(left, right);

        /// <inheritdoc/>
        public int Compare(ReadOnlySpan<long> left, ReadOnlySpan<long> right) => comparison.Compare(left, right);

        /// <inheritdoc/>
        public void Compare(Span<long> left, Span<long> right, Span<int> result) => comparison.Compare(left, right, result);

        /// <inheritdoc/>
        public void Equals(Span<long> left, Span<long> right, Span<bool> result) => comparison.Equals(left, right, result);

        /// <inheritdoc/>
        public void NotEquals(Span<long> left, Span<long> right, Span<bool> result) => comparison.NotEquals(left, right, result);

        /// <inheritdoc/>
        public void GreaterThan(Span<long> left, Span<long> right, Span<bool> result) => comparison.GreaterThan(left, right, result);

        /// <inheritdoc/>
        public void GreaterThanOrEquals(Span<long> left, Span<long> right, Span<bool> result) => comparison.GreaterThanOrEquals(left, right, result);

        /// <inheritdoc/>
        public void LessThan(Span<long> left, Span<long> right, Span<bool> result) => comparison.LessThan(left, right, result);

        /// <inheritdoc/>
        public void LessThanOrEquals(Span<long> left, Span<long> right, Span<bool> result) => comparison.LessThanOrEquals(left, right, result);
    }

    /// <summary>
    /// Burst-compiled unsigned long integer span operation.
    /// </summary>
    [BurstCompile]
    internal unsafe class BurstUlongOperation : ISpanNumberOperation<ulong>, ISpanShift<ulong>, ISpanEquals<ulong>, ISpanCompare<ulong>
    {
        /// <inheritdoc/>
        public bool Supported => BurstCompiler.IsEnabled;

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ShiftLeft(Span<ulong> src, int count, Span<ulong> result)
        {
            fixed (ulong* pSrc = src, pResult = result)
                BurstShiftLeft(pSrc, count, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ShiftRight(Span<ulong> src, int count, Span<ulong> result)
        {
            fixed (ulong* pSrc = src, pResult = result)
                BurstShiftRight(pSrc, count, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(Span<ulong> src, ulong operand, Span<ulong> result)
        {
            fixed (ulong* pSrc = src, pResult = result)
                BurstAdd(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Subtract(Span<ulong> src, ulong operand, Span<ulong> result)
        {
            fixed (ulong* pSrc = src, pResult = result)
                BurstSubtract(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Multiply(Span<ulong> src, ulong operand, Span<ulong> result)
        {
            fixed (ulong* pSrc = src, pResult = result)
                BurstMultiply(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Divide(Span<ulong> src, ulong operand, Span<ulong> result)
        {
            fixed (ulong* pSrc = src, pResult = result)
                BurstDivide(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Modulo(Span<ulong> src, ulong operand, Span<ulong> result)
        {
            fixed (ulong* pSrc = src, pResult = result)
                BurstModulo(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Max(Span<ulong> left, Span<ulong> right, Span<ulong> result)
        {
            fixed (ulong* pLeft = left, pRight = right, pResult = result)
                BurstMax(pLeft, pRight, pResult, left.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Min(Span<ulong> left, Span<ulong> right, Span<ulong> result)
        {
            fixed (ulong* pLeft = left, pRight = right, pResult = result)
                BurstMin(pLeft, pRight, pResult, left.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ulong GetMax(Span<ulong> src)
        {
            fixed (ulong* pSrc = src)
                return BurstGetMax(pSrc, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ulong GetMin(Span<ulong> src)
        {
            fixed (ulong* pSrc = src)
                return BurstGetMin(pSrc, src.Length);
        }

        [BurstCompile]
        private static void BurstAdd(in ulong* src, ulong operand, ulong* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] + operand;
            }
        }

        [BurstCompile]
        private static void BurstSubtract(in ulong* src, ulong operand, ulong* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] - operand;
            }
        }

        [BurstCompile]
        private static void BurstMultiply(in ulong* src, ulong operand, ulong* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] * operand;
            }
        }

        [BurstCompile]
        private static void BurstDivide(in ulong* src, ulong operand, ulong* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] / operand;
            }
        }

        [BurstCompile]
        private static void BurstModulo(in ulong* src, ulong operand, ulong* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] % operand;
            }
        }

        [BurstCompile]
        public static void BurstMax(in ulong* left, in ulong* right, ulong* result, int length)
        {
            for (var index = 0; index < length; index++)
            {
                var l = left[index];
                var r = right[index];
                result[index] = math.max(l, r);
            }
        }

        [BurstCompile]
        private static ulong BurstGetMax(in ulong* src, int length)
        {
            var max = src[0];
            for (var index = 0; index < length; index++)
            {
                var cur = src[index];
                max = math.max(max, cur);
            }

            return max;
        }

        [BurstCompile]
        private static void BurstMin(in ulong* left, in ulong* right, ulong* result, int length)
        {
            for (var index = 1; index < length; index++)
            {
                var l = left[index];
                var r = right[index];
                result[index] = math.min(l, r);
            }
        }

        [BurstCompile]
        private static ulong BurstGetMin(in ulong* src, int length)
        {
            var min = src[0];
            for (var index = 1; index < length; index++)
            {
                var cur = src[index];
                min = math.min(min, cur);
            }

            return min;
        }

        [BurstCompile]
        private static void BurstShiftLeft(in ulong* src, int count, ulong* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] << count;
            }
        }

        [BurstCompile]
        private static void BurstShiftRight(in ulong* src, int count, ulong* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] >> count;
            }
        }

        /// <inheritdoc/>
        public void AddMasked(Span<ulong> src, ulong operand, Span<ulong> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] + operand;
                }
            }
        }

        /// <inheritdoc/>
        public void SubtractMasked(Span<ulong> src, ulong operand, Span<ulong> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] - operand;
                }
            }
        }

        /// <inheritdoc/>
        public void MultiplyMasked(Span<ulong> src, ulong operand, Span<ulong> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] * operand;
                }
            }
        }

        /// <inheritdoc/>
        public void DivideMasked(Span<ulong> src, ulong operand, Span<ulong> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] / operand;
                }
            }
        }

        /// <inheritdoc/>
        public void ModuloMasked(Span<ulong> src, ulong operand, Span<ulong> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] % operand;
                }
            }
        }

        /// <inheritdoc/>
        public void MaxMasked(Span<ulong> left, Span<ulong> right, Span<ulong> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < left.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = left[i] > right[i] ? left[i] : right[i];
                }
            }
        }

        /// <inheritdoc/>
        public void MinMasked(Span<ulong> left, Span<ulong> right, Span<ulong> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < left.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = left[i] < right[i] ? left[i] : right[i];
                }
            }
        }

        /// <inheritdoc/>
        public void ShiftLeftMasked(Span<ulong> src, int count, Span<ulong> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] << count;
                }
            }
        }

        /// <inheritdoc/>
        public void ShiftRightMasked(Span<ulong> src, int count, Span<ulong> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] >> count;
                }
            }
        }


        private static readonly SimdNumberOperation<ulong> comparison = new();

        /// <inheritdoc/>
        public bool EqualsAll(ReadOnlySpan<ulong> left, ReadOnlySpan<ulong> right) => comparison.EqualsAll(left, right);

        /// <inheritdoc/>
        public bool EqualsAny(ReadOnlySpan<ulong> left, ReadOnlySpan<ulong> right) => comparison.EqualsAny(left, right);

        /// <inheritdoc/>
        public int Compare(ReadOnlySpan<ulong> left, ReadOnlySpan<ulong> right) => comparison.Compare(left, right);

        /// <inheritdoc/>
        public void Compare(Span<ulong> left, Span<ulong> right, Span<int> result) => comparison.Compare(left, right, result);

        /// <inheritdoc/>
        public void Equals(Span<ulong> left, Span<ulong> right, Span<bool> result) => comparison.Equals(left, right, result);

        /// <inheritdoc/>
        public void NotEquals(Span<ulong> left, Span<ulong> right, Span<bool> result) => comparison.NotEquals(left, right, result);

        /// <inheritdoc/>
        public void GreaterThan(Span<ulong> left, Span<ulong> right, Span<bool> result) => comparison.GreaterThan(left, right, result);

        /// <inheritdoc/>
        public void GreaterThanOrEquals(Span<ulong> left, Span<ulong> right, Span<bool> result) => comparison.GreaterThanOrEquals(left, right, result);

        /// <inheritdoc/>
        public void LessThan(Span<ulong> left, Span<ulong> right, Span<bool> result) => comparison.LessThan(left, right, result);

        /// <inheritdoc/>
        public void LessThanOrEquals(Span<ulong> left, Span<ulong> right, Span<bool> result) => comparison.LessThanOrEquals(left, right, result);
    }

    /// <summary>
    /// Burst-compiled floating-point span operation.
    /// </summary>
    [BurstCompile]
    internal unsafe class BurstFloatOperation : ISpanNumberOperation<float>, ISpanRealOperation<float>, ISpanEquals<float>, ISpanCompare<float>
    {
        /// <inheritdoc/>
        public bool Supported => BurstCompiler.IsEnabled;

        public void Clamp(Span<float> src, Span<float> min, Span<float> max, Span<float> result)
        {
            fixed (float* pSrc = src, pMin = min, pMax = max, pResult = result)
                BurstClamp(pSrc, pMin, pMax, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clamp(Span<float> src, float min, float max, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstClamp(pSrc, min, max, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Lerp(Span<float> x, Span<float> y, Span<float> amount, Span<float> result)
        {
            fixed (float* pX = x, pY = y, pAmount = amount, pResult = result)
                BurstLerp(pX, pY, pAmount, pResult, x.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Lerp(Span<float> x, float y, Span<float> amount, Span<float> result)
        {
            fixed (float* pX = x, pAmount = amount, pResult = result)
                BurstLerp(pX, y, pAmount, pResult, x.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Hypot(Span<float> x, Span<float> y, Span<float> result)
        {
            fixed (float* pX = x, pY = y, pResult = result)
                BurstHypot(pX, pY, pResult, x.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Hypot(Span<float> x, float y, Span<float> result)
        {
            fixed (float* pX = x, pResult = result)
                BurstHypot(pX, y, pResult, x.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Pow(Span<float> src, float exponent, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstPow(pSrc, exponent, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Pow(Span<float> src, Span<float> exponent, Span<float> result)
        {
            fixed (float* pSrc = src, pExp = exponent, pResult = result)
                BurstPow(pSrc, pExp, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Sin(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstSin(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Cos(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstCos(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Tan(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstTan(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Sinh(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstSinh(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Cosh(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstCosh(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Tanh(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstTanh(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Asin(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstAsin(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Acos(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstAcos(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Atan(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstAtan(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Asinh(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstAsinh(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Acosh(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstAcosh(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Atanh(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstAtanh(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Sqrt(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstSqrt(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Round(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstRound(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Exp(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstExp(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Log(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstLog(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Floor(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstFloor(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Ceiling(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstCeiling(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Truncate(Span<float> src, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstTruncate(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(Span<float> src, float operand, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstAdd(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Subtract(Span<float> src, float operand, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstSubtract(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Multiply(Span<float> src, float operand, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstMultiply(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Divide(Span<float> src, float operand, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstDivide(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Modulo(Span<float> src, float operand, Span<float> result)
        {
            fixed (float* pSrc = src, pResult = result)
                BurstModulo(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Max(Span<float> left, Span<float> right, Span<float> result)
        {
            fixed (float* pLeft = left, pRight = right, pResult = result)
                BurstMax(pLeft, pRight, pResult, left.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Min(Span<float> left, Span<float> right, Span<float> result)
        {
            fixed (float* pLeft = left, pRight = right, pResult = result)
                BurstMin(pLeft, pRight, pResult, left.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetMax(Span<float> src)
        {
            fixed (float* pSrc = src)
                return BurstGetMax(pSrc, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetMin(Span<float> src)
        {
            fixed (float* pSrc = src)
                return BurstGetMin(pSrc, src.Length);
        }

        [BurstCompile]
        private static void BurstClamp(in float* src, in float* min, in float* max, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.clamp(src[i], min[i], max[i]);
            }
        }

        [BurstCompile]
        private static void BurstClamp(in float* src, float min, float max, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.clamp(src[i], min, max);
            }
        }

        [BurstCompile]
        private static void BurstLerp(in float* x, in float* y, in float* amount, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.lerp(x[i], y[i], amount[i]);
            }
        }

        [BurstCompile]
        private static void BurstLerp(in float* x, float y, in float* amount, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.lerp(x[i], y, amount[i]);
            }
        }

        [BurstCompile]
        private static void BurstHypot(in float* x, in float* y, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.sqrt(math.mul(x[i], x[i]) + math.mul(y[i], y[i]));
            }
        }

        [BurstCompile]
        private static void BurstHypot(in float* x, float y, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.sqrt(math.mul(x[i], x[i]) + math.mul(y, y));
            }
        }

        [BurstCompile]
        private static void BurstPow(in float* src, float exponent, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.pow(src[i], exponent);
            }
        }

        [BurstCompile]
        private static void BurstPow(in float* src, in float* exponent, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.pow(src[i], exponent[i]);
            }
        }

        [BurstCompile]
        private static void BurstSin(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.sin(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstCos(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.cos(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstTan(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.tan(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstSinh(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.sinh(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstCosh(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.cosh(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstTanh(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.tanh(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstAsin(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.asin(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstAcos(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.acos(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstAtan(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.atan(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstAsinh(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                var x = src[i];
                result[i] = math.log(x + math.sqrt(x * x + 1f));
            }
        }

        [BurstCompile]
        private static void BurstAcosh(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                var x = src[i];
                result[i] = math.log(x + math.sqrt((x - 1f) * (x + 1f)));
            }
        }

        [BurstCompile]
        private static void BurstAtanh(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                var x = src[i];
                result[i] = 0.5f * math.log((1f + x) / (1f - x));
            }
        }

        [BurstCompile]
        private static void BurstSqrt(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.sqrt(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstRound(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.round(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstExp(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.exp(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstLog(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.log(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstFloor(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.floor(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstCeiling(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.ceil(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstTruncate(in float* src, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.trunc(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstAdd(in float* src, float operand, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] + operand;
            }
        }

        [BurstCompile]
        private static void BurstSubtract(in float* src, float operand, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] - operand;
            }
        }

        [BurstCompile]
        private static void BurstMultiply(in float* src, float operand, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] * operand;
            }
        }

        [BurstCompile]
        private static void BurstDivide(in float* src, float operand, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] / operand;
            }
        }

        [BurstCompile]
        private static void BurstModulo(in float* src, float operand, float* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] % operand;
            }
        }

        [BurstCompile]
        public static void BurstMax(in float* left, in float* right, float* result, int length)
        {
            for (var index = 0; index < length; index++)
            {
                var l = left[index];
                var r = right[index];
                result[index] = math.max(l, r);
            }
        }

        [BurstCompile]
        private static float BurstGetMax(in float* src, int length)
        {
            var max = src[0];
            for (var index = 0; index < length; index++)
            {
                var cur = src[index];
                max = math.max(max, cur);
            }

            return max;
        }

        [BurstCompile]
        private static void BurstMin(in float* left, in float* right, float* result, int length)
        {
            for (var index = 1; index < length; index++)
            {
                var l = left[index];
                var r = right[index];
                result[index] = math.min(l, r);
            }
        }

        [BurstCompile]
        private static float BurstGetMin(in float* src, int length)
        {
            var min = src[0];
            for (var index = 1; index < length; index++)
            {
                var cur = src[index];
                min = math.min(min, cur);
            }

            return min;
        }

        /// <inheritdoc/>
        public void AddMasked(Span<float> src, float operand, Span<float> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] + operand;
                }
            }
        }

        /// <inheritdoc/>
        public void SubtractMasked(Span<float> src, float operand, Span<float> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] - operand;
                }
            }
        }

        /// <inheritdoc/>
        public void MultiplyMasked(Span<float> src, float operand, Span<float> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] * operand;
                }
            }
        }

        /// <inheritdoc/>
        public void DivideMasked(Span<float> src, float operand, Span<float> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] / operand;
                }
            }
        }

        /// <inheritdoc/>
        public void ModuloMasked(Span<float> src, float operand, Span<float> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] % operand;
                }
            }
        }

        /// <inheritdoc/>
        public void MaxMasked(Span<float> left, Span<float> right, Span<float> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < left.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = left[i] > right[i] ? left[i] : right[i];
                }
            }
        }

        /// <inheritdoc/>
        public void MinMasked(Span<float> left, Span<float> right, Span<float> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < left.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = left[i] < right[i] ? left[i] : right[i];
                }
            }
        }


        private static readonly SimdNumberOperation<float> comparison = new();

        /// <inheritdoc/>
        public bool EqualsAll(ReadOnlySpan<float> left, ReadOnlySpan<float> right) => comparison.EqualsAll(left, right);

        /// <inheritdoc/>
        public bool EqualsAny(ReadOnlySpan<float> left, ReadOnlySpan<float> right) => comparison.EqualsAny(left, right);

        /// <inheritdoc/>
        public int Compare(ReadOnlySpan<float> left, ReadOnlySpan<float> right) => comparison.Compare(left, right);

        /// <inheritdoc/>
        public void Compare(Span<float> left, Span<float> right, Span<int> result) => comparison.Compare(left, right, result);

        /// <inheritdoc/>
        public void Equals(Span<float> left, Span<float> right, Span<bool> result) => comparison.Equals(left, right, result);

        /// <inheritdoc/>
        public void NotEquals(Span<float> left, Span<float> right, Span<bool> result) => comparison.NotEquals(left, right, result);

        /// <inheritdoc/>
        public void GreaterThan(Span<float> left, Span<float> right, Span<bool> result) => comparison.GreaterThan(left, right, result);

        /// <inheritdoc/>
        public void GreaterThanOrEquals(Span<float> left, Span<float> right, Span<bool> result) => comparison.GreaterThanOrEquals(left, right, result);

        /// <inheritdoc/>
        public void LessThan(Span<float> left, Span<float> right, Span<bool> result) => comparison.LessThan(left, right, result);

        /// <inheritdoc/>
        public void LessThanOrEquals(Span<float> left, Span<float> right, Span<bool> result) => comparison.LessThanOrEquals(left, right, result);
    }

    /// <summary>
    /// Burst-compiled double-precision floating-point span operation.
    /// </summary>
    [BurstCompile]
    internal unsafe class BurstDoubleOperation : ISpanNumberOperation<double>, ISpanRealOperation<double>, ISpanEquals<double>, ISpanCompare<double>
    {
        /// <inheritdoc/>
        public bool Supported => BurstCompiler.IsEnabled;

        public void Clamp(Span<double> src, Span<double> min, Span<double> max, Span<double> result)
        {
            fixed (double* pSrc = src, pMin = min, pMax = max, pResult = result)
                BurstClamp(pSrc, pMin, pMax, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clamp(Span<double> src, double min, double max, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstClamp(pSrc, min, max, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Lerp(Span<double> x, Span<double> y, Span<double> amount, Span<double> result)
        {
            fixed (double* pX = x, pY = y, pAmount = amount, pResult = result)
                BurstLerp(pX, pY, pAmount, pResult, x.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Lerp(Span<double> x, double y, Span<double> amount, Span<double> result)
        {
            fixed (double* pX = x, pAmount = amount, pResult = result)
                BurstLerp(pX, y, pAmount, pResult, x.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Hypot(Span<double> x, Span<double> y, Span<double> result)
        {
            fixed (double* pX = x, pY = y, pResult = result)
                BurstHypot(pX, pY, pResult, x.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Hypot(Span<double> x, double y, Span<double> result)
        {
            fixed (double* pX = x, pResult = result)
                BurstHypot(pX, y, pResult, x.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Pow(Span<double> src, double exponent, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstPow(pSrc, exponent, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Pow(Span<double> src, Span<double> exponent, Span<double> result)
        {
            fixed (double* pSrc = src, pExp = exponent, pResult = result)
                BurstPow(pSrc, pExp, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Sin(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstSin(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Cos(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstCos(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Tan(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstTan(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Sinh(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstSinh(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Cosh(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstCosh(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Tanh(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstTanh(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Asin(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstAsin(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Acos(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstAcos(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Atan(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstAtan(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Asinh(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstAsinh(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Acosh(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstAcosh(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Atanh(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstAtanh(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Sqrt(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstSqrt(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Round(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstRound(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Exp(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstExp(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Log(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstLog(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Floor(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstFloor(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Ceiling(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstCeiling(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Truncate(Span<double> src, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstTruncate(pSrc, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(Span<double> src, double operand, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstAdd(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Subtract(Span<double> src, double operand, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstSubtract(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Multiply(Span<double> src, double operand, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstMultiply(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Divide(Span<double> src, double operand, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstDivide(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Modulo(Span<double> src, double operand, Span<double> result)
        {
            fixed (double* pSrc = src, pResult = result)
                BurstModulo(pSrc, operand, pResult, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Max(Span<double> left, Span<double> right, Span<double> result)
        {
            fixed (double* pLeft = left, pRight = right, pResult = result)
                BurstMax(pLeft, pRight, pResult, left.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Min(Span<double> left, Span<double> right, Span<double> result)
        {
            fixed (double* pLeft = left, pRight = right, pResult = result)
                BurstMin(pLeft, pRight, pResult, left.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double GetMax(Span<double> src)
        {
            fixed (double* pSrc = src)
                return BurstGetMax(pSrc, src.Length);
        }

        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double GetMin(Span<double> src)
        {
            fixed (double* pSrc = src)
                return BurstGetMin(pSrc, src.Length);
        }

        [BurstCompile]
        private static void BurstClamp(in double* src, in double* min, in double* max, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.clamp(src[i], min[i], max[i]);
            }
        }

        [BurstCompile]
        private static void BurstClamp(in double* src, double min, double max, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.clamp(src[i], min, max);
            }
        }

        [BurstCompile]
        private static void BurstLerp(in double* x, in double* y, in double* amount, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.lerp(x[i], y[i], amount[i]);
            }
        }

        [BurstCompile]
        private static void BurstLerp(in double* x, double y, in double* amount, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.lerp(x[i], y, amount[i]);
            }
        }

        [BurstCompile]
        private static void BurstHypot(in double* x, in double* y, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.sqrt(math.mul(x[i], x[i]) + math.mul(y[i], y[i]));
            }
        }

        [BurstCompile]
        private static void BurstHypot(in double* x, double y, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.sqrt(math.mul(x[i], x[i]) + math.mul(y, y));
            }
        }

        [BurstCompile]
        private static void BurstPow(in double* src, double exponent, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.pow(src[i], exponent);
            }
        }

        [BurstCompile]
        private static void BurstPow(in double* src, in double* exponent, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.pow(src[i], exponent[i]);
            }
        }

        [BurstCompile]
        private static void BurstSin(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.sin(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstCos(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.cos(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstTan(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.tan(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstSinh(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.sinh(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstCosh(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.cosh(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstTanh(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.tanh(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstAsin(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.asin(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstAcos(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.acos(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstAtan(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.atan(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstAsinh(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                var x = src[i];
                result[i] = math.log(x + math.sqrt(x * x + 1f));
            }
        }

        [BurstCompile]
        private static void BurstAcosh(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                var x = src[i];
                result[i] = math.log(x + math.sqrt((x - 1f) * (x + 1f)));
            }
        }

        [BurstCompile]
        private static void BurstAtanh(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                var x = src[i];
                result[i] = 0.5f * math.log((1f + x) / (1f - x));
            }
        }

        [BurstCompile]
        private static void BurstSqrt(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.sqrt(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstRound(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.round(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstExp(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.exp(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstLog(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.log(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstFloor(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.floor(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstCeiling(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.ceil(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstTruncate(in double* src, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = math.trunc(src[i]);
            }
        }

        [BurstCompile]
        private static void BurstAdd(in double* src, double operand, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] + operand;
            }
        }

        [BurstCompile]
        private static void BurstSubtract(in double* src, double operand, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] - operand;
            }
        }

        [BurstCompile]
        private static void BurstMultiply(in double* src, double operand, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] * operand;
            }
        }

        [BurstCompile]
        private static void BurstDivide(in double* src, double operand, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] / operand;
            }
        }

        [BurstCompile]
        private static void BurstModulo(in double* src, double operand, double* result, int length)
        {
            for (var i = 0; i < length; i++)
            {
                result[i] = src[i] % operand;
            }
        }

        [BurstCompile]
        public static void BurstMax(in double* left, in double* right, double* result, int length)
        {
            for (var index = 0; index < length; index++)
            {
                var l = left[index];
                var r = right[index];
                result[index] = math.max(l, r);
            }
        }

        [BurstCompile]
        private static double BurstGetMax(in double* src, int length)
        {
            var max = src[0];
            for (var index = 0; index < length; index++)
            {
                var cur = src[index];
                max = math.max(max, cur);
            }

            return max;
        }

        [BurstCompile]
        private static void BurstMin(in double* left, in double* right, double* result, int length)
        {
            for (var index = 1; index < length; index++)
            {
                var l = left[index];
                var r = right[index];
                result[index] = math.min(l, r);
            }
        }

        [BurstCompile]
        private static double BurstGetMin(in double* src, int length)
        {
            var min = src[0];
            for (var index = 1; index < length; index++)
            {
                var cur = src[index];
                min = math.min(min, cur);
            }

            return min;
        }

        /// <inheritdoc/>
        public void AddMasked(Span<double> src, double operand, Span<double> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] + operand;
                }
            }
        }

        /// <inheritdoc/>
        public void SubtractMasked(Span<double> src, double operand, Span<double> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] - operand;
                }
            }
        }

        /// <inheritdoc/>
        public void MultiplyMasked(Span<double> src, double operand, Span<double> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] * operand;
                }
            }
        }

        /// <inheritdoc/>
        public void DivideMasked(Span<double> src, double operand, Span<double> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] / operand;
                }
            }
        }

        /// <inheritdoc/>
        public void ModuloMasked(Span<double> src, double operand, Span<double> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < src.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = src[i] % operand;
                }
            }
        }

        /// <inheritdoc/>
        public void MaxMasked(Span<double> left, Span<double> right, Span<double> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < left.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = left[i] > right[i] ? left[i] : right[i];
                }
            }
        }

        /// <inheritdoc/>
        public void MinMasked(Span<double> left, Span<double> right, Span<double> result, ReadOnlySpan<bool> mask)
        {
            for (var i = 0; i < left.Length; i++)
            {
                if (mask[i])
                {
                    result[i] = left[i] < right[i] ? left[i] : right[i];
                }
            }
        }


        private static readonly SimdNumberOperation<double> comparison = new();

        /// <inheritdoc/>
        public bool EqualsAll(ReadOnlySpan<double> left, ReadOnlySpan<double> right) => comparison.EqualsAll(left, right);

        /// <inheritdoc/>
        public bool EqualsAny(ReadOnlySpan<double> left, ReadOnlySpan<double> right) => comparison.EqualsAny(left, right);

        /// <inheritdoc/>
        public int Compare(ReadOnlySpan<double> left, ReadOnlySpan<double> right) => comparison.Compare(left, right);

        /// <inheritdoc/>
        public void Compare(Span<double> left, Span<double> right, Span<int> result) => comparison.Compare(left, right, result);

        /// <inheritdoc/>
        public void Equals(Span<double> left, Span<double> right, Span<bool> result) => comparison.Equals(left, right, result);

        /// <inheritdoc/>
        public void NotEquals(Span<double> left, Span<double> right, Span<bool> result) => comparison.NotEquals(left, right, result);

        /// <inheritdoc/>
        public void GreaterThan(Span<double> left, Span<double> right, Span<bool> result) => comparison.GreaterThan(left, right, result);

        /// <inheritdoc/>
        public void GreaterThanOrEquals(Span<double> left, Span<double> right, Span<bool> result) => comparison.GreaterThanOrEquals(left, right, result);

        /// <inheritdoc/>
        public void LessThan(Span<double> left, Span<double> right, Span<bool> result) => comparison.LessThan(left, right, result);

        /// <inheritdoc/>
        public void LessThanOrEquals(Span<double> left, Span<double> right, Span<bool> result) => comparison.LessThanOrEquals(left, right, result);
    }
    /// <summary>
    /// Burst Vector2 span operation.
    /// </summary>
    [BurstCompile]
    internal sealed class BurstVector2Operation : ISpanVectorOperation<Vector2>
    {
        private static readonly SimdVector2Operation operation = new();

        /// <inheritdoc/>
        public bool Supported => BurstCompiler.IsEnabled;

        /// <inheritdoc/>
        public void Dot(Span<Vector2> left, Span<Vector2> right, Span<Vector2> result) => operation.Dot(left, right, result);

        /// <inheritdoc/>
        public void Cross(Span<Vector2> left, Span<Vector2> right, Span<Vector2> result) => operation.Cross(left, right, result);

        /// <inheritdoc/>
        public void Normalize(Span<Vector2> src, Span<Vector2> result) => operation.Normalize(src, result);

        /// <inheritdoc/>
        public void Length(Span<Vector2> src, Span<float> result) => operation.Length(src, result);

        /// <inheritdoc/>
        public void LengthSquared(Span<Vector2> src, Span<float> result) => operation.LengthSquared(src, result);

        /// <inheritdoc/>
        public void Distance(Span<Vector2> left, Span<Vector2> right, Span<float> result) => operation.Distance(left, right, result);

        /// <inheritdoc/>
        public void DistanceSquared(Span<Vector2> left, Span<Vector2> right, Span<float> result) => operation.DistanceSquared(left, right, result);

        /// <inheritdoc/>
        public void Angle(Span<Vector2> left, Span<Vector2> right, Span<float> result) => operation.Angle(left, right, result);

        /// <inheritdoc/>
        public void Reflect(Span<Vector2> src, Span<Vector2> normal, Span<Vector2> result) => operation.Reflect(src, normal, result);

        /// <inheritdoc/>
        public void Refract(Span<Vector2> src, Span<Vector2> normal, Vector2 eta, Span<Vector2> result) => operation.Refract(src, normal, eta, result);

        /// <inheritdoc/>
        public void FaceForward(Span<Vector2> src, Span<Vector2> normal, Span<float> incident, Span<Vector2> result) => operation.FaceForward(src, normal, incident, result);

        /// <inheritdoc/>
        public void FaceForward(Span<Vector2> src, Span<Vector2> normal, Span<Vector2> result) => operation.FaceForward(src, normal, result);

        /// <inheritdoc/>
        public void MoveTowards(Span<Vector2> src, Span<Vector2> target, Span<float> maxDistanceDelta, Span<Vector2> result) => operation.MoveTowards(src, target, maxDistanceDelta, result);
    }

    /// <summary>
    /// Burst Vector3 span operation.
    /// </summary>
    [BurstCompile]
    internal sealed class BurstVector3Operation : ISpanVectorOperation<Vector3>
    {
        private static readonly SimdVector3Operation operation = new();

        /// <inheritdoc/>
        public bool Supported => BurstCompiler.IsEnabled;

        /// <inheritdoc/>
        public void Dot(Span<Vector3> left, Span<Vector3> right, Span<Vector3> result) => operation.Dot(left, right, result);

        /// <inheritdoc/>
        public void Cross(Span<Vector3> left, Span<Vector3> right, Span<Vector3> result) => operation.Cross(left, right, result);

        /// <inheritdoc/>
        public void Normalize(Span<Vector3> src, Span<Vector3> result) => operation.Normalize(src, result);

        /// <inheritdoc/>
        public void Length(Span<Vector3> src, Span<float> result) => operation.Length(src, result);

        /// <inheritdoc/>
        public void LengthSquared(Span<Vector3> src, Span<float> result) => operation.LengthSquared(src, result);

        /// <inheritdoc/>
        public void Distance(Span<Vector3> left, Span<Vector3> right, Span<float> result) => operation.Distance(left, right, result);

        /// <inheritdoc/>
        public void DistanceSquared(Span<Vector3> left, Span<Vector3> right, Span<float> result) => operation.DistanceSquared(left, right, result);

        /// <inheritdoc/>
        public void Angle(Span<Vector3> left, Span<Vector3> right, Span<float> result) => operation.Angle(left, right, result);

        /// <inheritdoc/>
        public void Reflect(Span<Vector3> src, Span<Vector3> normal, Span<Vector3> result) => operation.Reflect(src, normal, result);

        /// <inheritdoc/>
        public void Refract(Span<Vector3> src, Span<Vector3> normal, Vector3 eta, Span<Vector3> result) => operation.Refract(src, normal, eta, result);

        /// <inheritdoc/>
        public void FaceForward(Span<Vector3> src, Span<Vector3> normal, Span<float> incident, Span<Vector3> result) => operation.FaceForward(src, normal, incident, result);

        /// <inheritdoc/>
        public void FaceForward(Span<Vector3> src, Span<Vector3> normal, Span<Vector3> result) => operation.FaceForward(src, normal, result);

        /// <inheritdoc/>
        public void MoveTowards(Span<Vector3> src, Span<Vector3> target, Span<float> maxDistanceDelta, Span<Vector3> result) => operation.MoveTowards(src, target, maxDistanceDelta, result);
    }

    /// <summary>
    /// Burst Vector4 span operation.
    /// </summary>
    [BurstCompile]
    internal sealed class BurstVector4Operation : ISpanVectorOperation<Vector4>
    {
        private static readonly SimdVector4Operation operation = new();

        /// <inheritdoc/>
        public bool Supported => BurstCompiler.IsEnabled;

        /// <inheritdoc/>
        public void Dot(Span<Vector4> left, Span<Vector4> right, Span<Vector4> result) => operation.Dot(left, right, result);

        /// <inheritdoc/>
        public void Cross(Span<Vector4> left, Span<Vector4> right, Span<Vector4> result) => operation.Cross(left, right, result);

        /// <inheritdoc/>
        public void Normalize(Span<Vector4> src, Span<Vector4> result) => operation.Normalize(src, result);

        /// <inheritdoc/>
        public void Length(Span<Vector4> src, Span<float> result) => operation.Length(src, result);

        /// <inheritdoc/>
        public void LengthSquared(Span<Vector4> src, Span<float> result) => operation.LengthSquared(src, result);

        /// <inheritdoc/>
        public void Distance(Span<Vector4> left, Span<Vector4> right, Span<float> result) => operation.Distance(left, right, result);

        /// <inheritdoc/>
        public void DistanceSquared(Span<Vector4> left, Span<Vector4> right, Span<float> result) => operation.DistanceSquared(left, right, result);

        /// <inheritdoc/>
        public void Angle(Span<Vector4> left, Span<Vector4> right, Span<float> result) => operation.Angle(left, right, result);

        /// <inheritdoc/>
        public void Reflect(Span<Vector4> src, Span<Vector4> normal, Span<Vector4> result) => operation.Reflect(src, normal, result);

        /// <inheritdoc/>
        public void Refract(Span<Vector4> src, Span<Vector4> normal, Vector4 eta, Span<Vector4> result) => operation.Refract(src, normal, eta, result);

        /// <inheritdoc/>
        public void FaceForward(Span<Vector4> src, Span<Vector4> normal, Span<float> incident, Span<Vector4> result) => operation.FaceForward(src, normal, incident, result);

        /// <inheritdoc/>
        public void FaceForward(Span<Vector4> src, Span<Vector4> normal, Span<Vector4> result) => operation.FaceForward(src, normal, result);

        /// <inheritdoc/>
        public void MoveTowards(Span<Vector4> src, Span<Vector4> target, Span<float> maxDistanceDelta, Span<Vector4> result) => operation.MoveTowards(src, target, maxDistanceDelta, result);
    }

}
