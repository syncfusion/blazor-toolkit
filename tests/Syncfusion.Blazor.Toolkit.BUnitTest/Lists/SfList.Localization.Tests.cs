using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    public class SfListLocalizationTests : BunitTestContext
    {
        [Fact]
        public void BuiltInText_UsesLocalizedResources()
        {
            Services.AddSingleton<IStringLocalizerFactory>(new DictionaryLocalizerFactory(new Dictionary<string, string>
            {
                ["List_FilterPlaceholder"] = "Rechercher",
                ["List_Loading"] = "Chargement",
                ["List_Error"] = "Erreur de chargement.",
                ["List_Empty"] = "Aucun élément.",
                ["List_Expand"] = "Développer {0}",
                ["List_Collapse"] = "Réduire {0}",
                ["List_Check"] = "Cocher {0}"
            }));

            var list = RenderComponent<SfList<TestItem>>(parameters => parameters
                .Add(component => component.AllowFiltering, true)
                .Add(component => component.CheckMode, ListCheckMode.Multiple)
                .Add(component => component.DataSource, CreateItems())
                .Add(component => component.TextField, nameof(TestItem.Text))
                .Add(component => component.ChildItemsField, nameof(TestItem.Children)));

            Assert.Equal("Rechercher", list.Find("[data-testid='list-filter']").GetAttribute("placeholder"));
            Assert.Equal("Cocher Parent", list.Find("[data-testid='list-checkbox']").GetAttribute("aria-label"));
            Assert.Equal("Développer Parent", list.Find("[data-testid='list-expand']").GetAttribute("aria-label"));
            list.Find("[data-testid='list-expand']").Click();
            Assert.Equal("Réduire Parent", list.Find("[data-testid='list-expand']").GetAttribute("aria-label"));

            var loading = RenderComponent<SfList<TestItem>>(parameters => parameters.Add(component => component.IsLoading, true));
            Assert.Equal("Chargement", loading.Find("[data-testid='list-loading']").TextContent);

            var error = RenderComponent<SfList<TestItem>>(parameters => parameters.Add(component => component.HasError, true));
            Assert.Equal("Erreur de chargement.", error.Find("[data-testid='list-error']").TextContent.Trim());

            var empty = RenderComponent<SfList<TestItem>>(parameters => parameters.Add(component => component.DataSource, Array.Empty<TestItem>()));
            Assert.Equal("Aucun élément.", empty.Find("[data-testid='list-empty']").TextContent.Trim());
        }

        [Fact]
        public void DefaultResources_PreserveExistingEnglishText()
        {
            var list = RenderComponent<SfList<TestItem>>(parameters => parameters
                .Add(component => component.AllowFiltering, true)
                .Add(component => component.CheckMode, ListCheckMode.Multiple)
                .Add(component => component.DataSource, CreateItems())
                .Add(component => component.TextField, nameof(TestItem.Text))
                .Add(component => component.ChildItemsField, nameof(TestItem.Children)));

            Assert.Equal("Search", list.Find("[data-testid='list-filter']").GetAttribute("placeholder"));
            Assert.Equal("Check Parent", list.Find("[data-testid='list-checkbox']").GetAttribute("aria-label"));
            Assert.Equal("Expand Parent", list.Find("[data-testid='list-expand']").GetAttribute("aria-label"));

            var loading = RenderComponent<SfList<TestItem>>(parameters => parameters.Add(component => component.IsLoading, true));
            Assert.Equal("Loading", loading.Find("[data-testid='list-loading']").TextContent);

            var error = RenderComponent<SfList<TestItem>>(parameters => parameters.Add(component => component.HasError, true));
            Assert.Equal("The list could not be loaded.", error.Find("[data-testid='list-error']").TextContent.Trim());

            var empty = RenderComponent<SfList<TestItem>>(parameters => parameters.Add(component => component.DataSource, Array.Empty<TestItem>()));
            Assert.Equal("No items to display.", empty.Find("[data-testid='list-empty']").TextContent.Trim());
        }

        [Fact]
        public void MissingOrEmptyResources_KeepEnglishFallbacksAndUserOverrides()
        {
            Services.AddSingleton<IStringLocalizerFactory>(new DictionaryLocalizerFactory(new Dictionary<string, string>
            {
                ["List_Loading"] = string.Empty
            }));

            var list = RenderComponent<SfList<TestItem>>(parameters => parameters
                .Add(component => component.AllowFiltering, true)
                .Add(component => component.CheckMode, ListCheckMode.Multiple)
                .Add(component => component.DataSource, CreateItems())
                .Add(component => component.TextField, nameof(TestItem.Text))
                .Add(component => component.ChildItemsField, nameof(TestItem.Children)));

            Assert.Equal("Search", list.Find("[data-testid='list-filter']").GetAttribute("placeholder"));
            Assert.Equal("Check Parent", list.Find("[data-testid='list-checkbox']").GetAttribute("aria-label"));
            Assert.Equal("Expand Parent", list.Find("[data-testid='list-expand']").GetAttribute("aria-label"));
            list.Find("[data-testid='list-expand']").Click();
            Assert.Equal("Collapse Parent", list.Find("[data-testid='list-expand']").GetAttribute("aria-label"));

            var loading = RenderComponent<SfList<TestItem>>(parameters => parameters.Add(component => component.IsLoading, true));
            Assert.Equal("Loading", loading.Find("[data-testid='list-loading']").TextContent);

            var error = RenderComponent<SfList<TestItem>>(parameters => parameters.Add(component => component.HasError, true));
            Assert.Equal("The list could not be loaded.", error.Find("[data-testid='list-error']").TextContent.Trim());

            var custom = RenderComponent<SfList<TestItem>>(parameters => parameters
                .Add(component => component.AllowFiltering, true)
                .Add(component => component.FilterBarPlaceholder, "Find items")
                .Add(component => component.EmptyTemplate, (RenderFragment)(builder => builder.AddContent(0, "Custom empty")))
                .Add(component => component.DataSource, Array.Empty<TestItem>()));
            Assert.Equal("Find items", custom.Find("[data-testid='list-filter']").GetAttribute("placeholder"));
            Assert.Equal("Custom empty", custom.Find("[data-testid='list-empty']").TextContent.Trim());
        }

        private static TestItem[] CreateItems() =>
        [
            new()
            {
                Text = "Parent",
                Children = [new TestItem { Text = "Child" }]
            }
        ];

        private sealed class TestItem
        {
            public string Text { get; set; } = string.Empty;

            public List<TestItem>? Children { get; set; }
        }

        private sealed class DictionaryLocalizerFactory(Dictionary<string, string> values) : IStringLocalizerFactory
        {
            private readonly IStringLocalizer _localizer = new DictionaryLocalizer(values);

            public IStringLocalizer Create(Type resourceSource) => _localizer;

            public IStringLocalizer Create(string baseName, string location) => _localizer;
        }

        private sealed class DictionaryLocalizer(Dictionary<string, string> values) : IStringLocalizer
        {
            public LocalizedString this[string name] => GetLocalizedString(name, []);

            public LocalizedString this[string name, params object[] arguments] => GetLocalizedString(name, arguments);

            public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];

            private LocalizedString GetLocalizedString(string name, object[] arguments)
            {
                if (!values.TryGetValue(name, out string? value))
                {
                    return new LocalizedString(name, name, resourceNotFound: true);
                }

                if (string.IsNullOrEmpty(value))
                {
                    return new LocalizedString(name, value ?? string.Empty, resourceNotFound: false);
                }

                return new LocalizedString(
                    name,
                    arguments.Length == 0 ? value : string.Format(CultureInfo.CurrentCulture, value, arguments),
                    resourceNotFound: false);
            }
        }
    }
}
