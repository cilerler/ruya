using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading;

namespace Ruya.Primitives;

public static class EnumExtensions
{
    private static readonly ConcurrentDictionary<Enum, Lazy<string>> DisplayNameCache = new();
    private static readonly ConcurrentDictionary<(Type, string), Lazy<Enum>> ReverseCache = new();

    extension(Enum enumValue)
    {
        /// <summary>
        /// Retrieves the first custom attribute of the specified type for a given enum value.
        /// Returns null if no attribute is found.
        /// </summary>
        public T? GetAttributeOfType<T>() where T : Attribute
        {
            ArgumentNullException.ThrowIfNull(enumValue);

            return enumValue
                .GetType()
                .GetMember(enumValue.ToString())
                .FirstOrDefault()?
                .GetCustomAttribute<T>(inherit: false);
        }

        /// <summary>
        /// Returns the [Display(Name="...")] attribute value if present; otherwise, the enum's name.
        /// If used on a flags enum with multiple bits set, the raw 'ToString()' will be returned
        /// (e.g., "ValueA, ValueB").
        /// </summary>
        public string GetDisplayName()
        {
            ArgumentNullException.ThrowIfNull(enumValue);

            return DisplayNameCache.GetOrAdd(enumValue,
                static e => new Lazy<string>(
                    () => e.GetAttributeOfType<DisplayAttribute>()?.Name ?? e.ToString(),
                    LazyThreadSafetyMode.ExecutionAndPublication)).Value;
        }

        /// <summary>
        /// For a [Flags] enum, joins each set bit's display name with a comma.
        /// For a non-flags enum, simply returns GetDisplayName().
        /// </summary>
        public string GetFlagsDisplayName()
        {
            ArgumentNullException.ThrowIfNull(enumValue);

            var enumType = enumValue.GetType();
            if (!enumType.IsDefined(typeof(FlagsAttribute), false))
                return enumValue.GetDisplayName();

            var valueBits = ToUInt64Bits(enumValue);
            var activeBits = Enum.GetValues(enumType)
                .Cast<Enum>()
                .Select(bit => (Value: bit, Bits: ToUInt64Bits(bit)))
                .Where(bit => IsSingleBit(bit.Bits) && (valueBits & bit.Bits) == bit.Bits)
                .GroupBy(bit => bit.Bits)
                .Select(group => group.First().Value.GetDisplayName());

            return string.Join(", ", activeBits);
        }
    }

    extension(string displayName)
    {
        /// <summary>
        /// Converts the specified displayName to the matching enum value of type T.
        /// - Ignores case
        /// - Throws if displayName is null, empty, or not found
        /// - Throws if multiple values share the same display name
        /// </summary>
        public T ToEnum<T>() where T : Enum
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

            var key = (typeof(T), displayName.ToUpperInvariant());

            return (T)ReverseCache.GetOrAdd(key,
                static k => new Lazy<Enum>(() =>
                {
                    var matches = Enum.GetValues(k.Item1)
                        .Cast<Enum>()
                        .Where(v => string.Equals(v.GetDisplayName(), k.Item2, StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    return matches.Count switch
                    {
                        0 => throw new ArgumentException($"No enum value of type {k.Item1} found with display name '{k.Item2}'."),
                        1 => matches[0],
                        _ => throw new ArgumentException($"Multiple enum values of type {k.Item1} share the display name '{k.Item2}'.")
                    };
                }, LazyThreadSafetyMode.ExecutionAndPublication)).Value;
        }

        /// <summary>
        /// Converts a comma-separated string of display names into a single [Flags] enum value.
        /// Will throw if the enum is not marked with [Flags] or if any display name is invalid.
        /// </summary>
        public T ToFlagsEnum<T>() where T : Enum
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

            var enumType = typeof(T);
            if (!enumType.IsDefined(typeof(FlagsAttribute), false))
                return displayName.ToEnum<T>();

            var parts = displayName.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var accumulatedValue = parts
                .Select(part => ToUInt64Bits(part.ToEnum<T>()))
                .Aggregate(0UL, (acc, val) => acc | val);

            return (T)Enum.ToObject(enumType, ToUnderlyingValue(enumType, accumulatedValue));
        }
    }

    /// <summary>
    /// Returns all display names for the enum type T, including [Display(Name="...")] overrides.
    /// </summary>
    [SuppressMessage("Design", "CA1002", Justification = "The List return type is retained for binary compatibility.")]
    public static List<string> GetAllDisplayNames<T>() where T : Enum
    {
        return Enum.GetValues(typeof(T))
            .Cast<Enum>()
            .Select(e => e.GetDisplayName())
            .ToList();
    }

    private static bool IsSingleBit(ulong value) => value != 0 && (value & (value - 1)) == 0;

    private static ulong ToUInt64Bits(Enum value)
    {
        return Type.GetTypeCode(Enum.GetUnderlyingType(value.GetType())) switch
        {
            TypeCode.SByte => unchecked((byte)Convert.ToSByte(value, CultureInfo.InvariantCulture)),
            TypeCode.Byte => Convert.ToByte(value, CultureInfo.InvariantCulture),
            TypeCode.Int16 => unchecked((ushort)Convert.ToInt16(value, CultureInfo.InvariantCulture)),
            TypeCode.UInt16 => Convert.ToUInt16(value, CultureInfo.InvariantCulture),
            TypeCode.Int32 => unchecked((uint)Convert.ToInt32(value, CultureInfo.InvariantCulture)),
            TypeCode.UInt32 => Convert.ToUInt32(value, CultureInfo.InvariantCulture),
            TypeCode.Int64 => unchecked((ulong)Convert.ToInt64(value, CultureInfo.InvariantCulture)),
            TypeCode.UInt64 => Convert.ToUInt64(value, CultureInfo.InvariantCulture),
            _ => throw new InvalidOperationException($"Unsupported enum underlying type for {value.GetType()}.")
        };
    }

    private static object ToUnderlyingValue(Type enumType, ulong value)
    {
        return Type.GetTypeCode(Enum.GetUnderlyingType(enumType)) switch
        {
            TypeCode.SByte => unchecked((sbyte)(byte)value),
            TypeCode.Byte => (byte)value,
            TypeCode.Int16 => unchecked((short)(ushort)value),
            TypeCode.UInt16 => (ushort)value,
            TypeCode.Int32 => unchecked((int)(uint)value),
            TypeCode.UInt32 => (uint)value,
            TypeCode.Int64 => unchecked((long)value),
            TypeCode.UInt64 => value,
            _ => throw new InvalidOperationException($"Unsupported enum underlying type for {enumType}.")
        };
    }
}
