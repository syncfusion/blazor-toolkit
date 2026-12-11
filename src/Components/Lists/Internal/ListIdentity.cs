using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace Syncfusion.Blazor.Toolkit.Internal
{
    /// <summary>Resolves item text, value, key, icon, disabled, group, and children. Selector wins over field.</summary>
    /// <typeparam name="TItem">The type of the data item.</typeparam>
    internal sealed class ListIdentity<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] TItem>
    {
        private const int DepthCap = 32;

        private Func<TItem, string?>? _text;
        private Func<TItem, object?>? _value;
        private Func<TItem, object?>? _key; // assigned from ItemKey or a field reader
        private Func<TItem, string?>? _icon;
        private Func<TItem, bool>? _disabled;
        private Func<TItem, string?>? _group;
        private Func<TItem, IEnumerable<TItem>?>? _children;
        private IEqualityComparer? _keyComparer;
        private IEqualityComparer? _itemComparer;

        /// <summary>Gets the maximum nesting depth.</summary>
        public static int MaximumDepth => DepthCap;

        /// <summary>Binds selectors and field names. Selectors win.</summary>
        public void Configure(
            Func<TItem, string?>? textSelector,
            string? textField,
            Func<TItem, object?>? valueSelector,
            string? valueField,
            Func<TItem, object>? itemKey,
            Func<TItem, string?>? iconSelector,
            string? iconField,
            Func<TItem, bool>? disabledSelector,
            string? disabledField,
            Func<TItem, string?>? groupSelector,
            string? groupField,
            Func<TItem, IEnumerable<TItem>?>? childSelector,
            string? childField,
            IEqualityComparer? comparer,
            IEqualityComparer? keyComparer = null)
        {
            _text = textSelector ?? Field<string?>(textField) ?? Field<string?>("Text");
            _value = valueSelector ?? ValueField(valueField);
            _key = itemKey ?? valueSelector ?? KeyField(valueField);
            _icon = iconSelector ?? Field<string?>(iconField);
            _disabled = disabledSelector ?? BoolField(disabledField);
            _group = groupSelector ?? Field<string?>(groupField);
            _children = childSelector ?? ChildrenField(childField);
            _itemComparer = comparer;
            _keyComparer = keyComparer;
        }

        /// <summary>Gets display text. Unknown fields fall back to <see cref="object.ToString"/>.</summary>
        public string Text(TItem item)
        {
            return _text is not null ? _text(item) ?? string.Empty : item?.ToString() ?? string.Empty;
        }

        /// <summary>Gets the bind value. Falls back to the item.</summary>
        public object? Value(TItem item)
        {
            return _value is null ? item : _value(item) ?? item;
        }

        /// <summary>Gets the stable key. Order is item key, value selector, value field, then the item.</summary>
        public object? Key(TItem item)
        {
            return _key is null ? item : _key(item);
        }

        /// <summary>Gets the icon class, if any.</summary>
        public string? Icon(TItem item)
        {
            return _icon?.Invoke(item);
        }

        /// <summary>Gets whether the item is disabled.</summary>
        public bool Disabled(TItem item)
        {
            return _disabled?.Invoke(item) == true;
        }

        /// <summary>Gets the group label, if any.</summary>
        public string? Group(TItem item)
        {
            return _group?.Invoke(item);
        }

        /// <summary>Gets child items, if any.</summary>
        public IEnumerable<TItem>? Children(TItem item)
        {
            return _children?.Invoke(item);
        }

        /// <summary>Gets whether grouping is configured.</summary>
        public bool HasGrouping => _group is not null;

        /// <summary>Gets whether nesting is configured.</summary>
        public bool HasChildren => _children is not null;

        /// <summary>Gets whether identity is the item itself rather than a configured key.</summary>
        public bool UsesItemIdentity => _key is null;

        /// <summary>Compares keys. Item identity uses the item comparer. Configured keys use the key comparer.</summary>
        public bool KeysEqual(object? left, object? right)
        {
            return UsesItemIdentity
                ? ItemsEqual(AsItem(left), AsItem(right))
                : _keyComparer is not null
                    ? _keyComparer.Equals(left, right)
                    : EqualityComparer<object?>.Default.Equals(left, right);
        }

        private static TItem AsItem(object? value)
        {
            return value is TItem item ? item : default!;
        }

        /// <summary>Compares items when no key selector is configured. Uses the item comparer, then the default item comparer.</summary>
        public bool ItemsEqual(TItem left, TItem right)
        {
            return _itemComparer is not null
                ? _itemComparer.Equals(left, right)
                : EqualityComparer<TItem>.Default.Equals(left, right);
        }

        private static Func<TItem, object?>? KeyField(string? valueField)
        {
            return Field<object?>(valueField);
        }

        private static Func<TItem, object?>? ValueField(string? name)
        {
            PropertyInfo? property = Property(name);
            return property is null ? null : item => property.GetValue(item);
        }

        private static Func<TItem, T>? Field<T>(string? name)
        {
            PropertyInfo? property = Property(name);
            return property is null
                ? null
                : item =>
                {
                    object? value = property.GetValue(item);
                    return value is T typed
                        ? typed
                        : typeof(T) == typeof(string) && value is not null ? (T)(object)value.ToString()! : default!;
                };
        }

        private static Func<TItem, bool>? BoolField(string? name)
        {
            PropertyInfo? property = Property(name);
            return property is null || property.PropertyType != typeof(bool)
                ? null
                : item => property.GetValue(item) is true;
        }

        private static Func<TItem, IEnumerable<TItem>?>? ChildrenField(string? name)
        {
            PropertyInfo? property = Property(name);
            return property is null || !typeof(IEnumerable<TItem>).IsAssignableFrom(property.PropertyType)
                ? null
                : item => property.GetValue(item) as IEnumerable<TItem>;
        }

        private static PropertyInfo? Property(string? name)
        {
            return string.IsNullOrWhiteSpace(name)
                ? null
                : typeof(TItem).GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
        }
    }
}
