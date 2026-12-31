using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace Syncfusion.Blazor.Toolkit.Tests
{
    /// <summary>
    /// bUnit 1.x parameter-tuple call shapes kept for the existing suite after the move to bUnit 2.x
    /// (see scripts/migrate-bunit-v2.py). New tests use the typed <c>Render</c> builder instead.
    /// </summary>
    public static class BunitV1Compat
    {
        public static IRenderedComponent<TComponent> RenderWithParameters<TComponent>(
            this BunitContext context,
            params (string Name, object? Value)[] parameters)
            where TComponent : IComponent
        {
            ArgumentNullException.ThrowIfNull(context);
            return context.Render<TComponent>(builder => Apply(builder, parameters));
        }

        public static void RenderWithParameters<TComponent>(
            this IRenderedComponent<TComponent> component,
            params (string Name, object? Value)[] parameters)
            where TComponent : IComponent
        {
            component.Render(builder => Apply(builder, parameters));
        }

        /// <summary>
        /// bUnit 1.x <c>FindAll(selector, enableAutoRefresh: true)</c>: the returned list re-queries the markup on every
        /// access, so assertions made after a re-render see the new elements.
        /// </summary>
        public static IReadOnlyList<IElement> FindAll<TComponent>(
            this IRenderedComponent<TComponent> component,
            string cssSelector,
            bool enableAutoRefresh)
            where TComponent : IComponent
        {
            return enableAutoRefresh
                ? new RefreshingElementList(() => component.FindAll(cssSelector))
                : component.FindAll(cssSelector);
        }

        private sealed class RefreshingElementList(Func<IReadOnlyList<IElement>> query) : IReadOnlyList<IElement>
        {
            public IElement this[int index] => query()[index];

            public int Count => query().Count;

            public IEnumerator<IElement> GetEnumerator() => query().GetEnumerator();

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        private static void Apply<TComponent>(ComponentParameterCollectionBuilder<TComponent> builder, (string Name, object? Value)[] parameters)
            where TComponent : IComponent
        {
            foreach ((string name, object? value) in parameters)
            {
                builder.TryAdd(name, value);
            }
        }
    }
}
