using System.Collections;
using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Lists
{
    public class SfListReportedDefectsTests : BunitTestContext
    {
        private const string Item = "[data-testid='list-item']";
        private const string Root = "[data-testid='list-root']";

        [Fact]
        public void Drag_DataBoundClickAndSubThresholdMovement_ShowNoPreviewAndPreserveSelection()
        {
            var clicked = false;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.OnItemClick, _ => clicked = true));

            cut.FindAll(Item)[0].PointerDown(new PointerEventArgs { Button = 0, ClientX = 10, ClientY = 20 });
            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 13, ClientY = 23 });

            Assert.Empty(cut.FindAll("[data-testid='list-drag-preview']"));
            Assert.DoesNotContain("e-list-drag-active", cut.Find(Root).ClassName);
            Assert.DoesNotContain(cut.FindAll(Item), item => item.ClassName.Contains("e-list-item-dragging", StringComparison.Ordinal));

            cut.FindAll(Item)[0].PointerUp(new PointerEventArgs { Button = 0, ClientX = 13, ClientY = 23 });
            cut.FindAll(Item)[0].Click();

            Assert.True(clicked);
            Assert.Contains("e-list-item-selected", cut.FindAll(Item)[0].ClassName);
            Assert.Equal(new[] { "A", "B" }, cut.FindAll("[data-testid='list-item-text']").Select(item => item.TextContent).ToArray());
        }

        [Fact]
        public void Drag_DataBoundMovementAtThresholdActivatesPreviewAndReordersOnce()
        {
            var callbacks = new List<string>();
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.DragStart, _ => callbacks.Add("start"))
                .Add(list => list.OnDrop, _ => callbacks.Add("drop"))
                .Add(list => list.Dropped, _ => callbacks.Add("dropped")));

            cut.FindAll(Item)[0].PointerDown(new PointerEventArgs { Button = 0, ClientX = 10, ClientY = 20 });
            Assert.Empty(cut.FindAll("[data-testid='list-drag-preview']"));

            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 15, ClientY = 20 });
            Assert.NotEmpty(cut.FindAll("[data-testid='list-drag-preview']"));
            Assert.Contains("e-list-drag-active", cut.Find(Root).ClassName);
            Assert.Contains("e-list-item-dragging", cut.FindAll(Item)[0].ClassName);

            cut.FindAll(Item)[1].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 25, ClientY = 30 });
            var preview = cut.Find("[data-testid='list-drag-preview']");
            Assert.Contains("left: 37px", preview.GetAttribute("style"), StringComparison.Ordinal);
            Assert.Contains("top: 42px", preview.GetAttribute("style"), StringComparison.Ordinal);
            Assert.Contains("e-list-item-drop-target", cut.FindAll(Item)[1].ClassName);

            cut.FindAll(Item)[1].PointerUp(new PointerEventArgs { Button = 0 });
            cut.FindAll(Item)[1].PointerUp(new PointerEventArgs { Button = 0 });

            Assert.Equal(new[] { "start", "drop", "dropped" }, callbacks);
            Assert.Equal(new[] { "B", "A" }, cut.FindAll("[data-testid='list-item-text']").Select(item => item.TextContent).ToArray());
        }

        [Fact]
        public async Task Drag_DataBoundDragStartRunsAtActivationAndDropCallbacksBracketCommit()
        {
            var callbacks = new List<string>();
            string[]? orderAtDrop = null;
            string[]? orderAtDropped = null;
            IRenderedComponent<SfList<string>>? cut = null;
            cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.DragStart, _ => callbacks.Add("start"))
                .Add(list => list.OnDrop, _ =>
                {
                    callbacks.Add("drop");
                    orderAtDrop = cut!.FindAll("[data-testid='list-item'] [data-testid='list-item-text']")
                        .Select(item => item.TextContent).ToArray();
                })
                .Add(list => list.Dropped, _ =>
                {
                    callbacks.Add("dropped");
                    orderAtDropped = _.OrderedKeys.Cast<string>().ToArray();
                }));

            await cut.FindAll(Item)[0].TriggerEventAsync("onpointerdown", new PointerEventArgs { Button = 0, ClientX = 10, ClientY = 20 });
            Assert.Empty(callbacks);

            await cut.FindAll(Item)[0].TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 14, ClientY = 20 });
            Assert.Empty(callbacks);

            await cut.FindAll(Item)[0].TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 15, ClientY = 20 });
            Assert.Equal(new[] { "start" }, callbacks);

            await cut.FindAll(Item)[1].TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 25, ClientY = 20 });
            await cut.FindAll(Item)[1].TriggerEventAsync("onpointerup", new PointerEventArgs { Button = 0 });

            Assert.Equal(new[] { "start", "drop", "dropped" }, callbacks);
            Assert.Equal(new[] { "A", "B" }, orderAtDrop);
            Assert.Equal(new[] { "B", "A" }, orderAtDropped);
            Assert.Equal(new[] { "B", "A" }, cut.FindAll("[data-testid='list-item-text']")
                .Select(item => item.TextContent).ToArray());
        }

        [Fact]
        public async Task Drag_DataBoundDragStartCancellationAtActivationPreventsDropAndReorder()
        {
            int dropCount = 0;
            int droppedCount = 0;
            int startCount = 0;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.DragStart, EventCallback.Factory.Create<ListDragStartEventArgs<string>>(this, args =>
                {
                    startCount++;
                    args.Cancel = true;
                    return Task.CompletedTask;
                }))
                .Add(list => list.OnDrop, EventCallback.Factory.Create<ListDropEventArgs<string>>(this, _ => dropCount++))
                .Add(list => list.Dropped, EventCallback.Factory.Create<ListDroppedEventArgs<string>>(this, _ => droppedCount++)));

            await cut.FindAll(Item)[0].TriggerEventAsync("onpointerdown", new PointerEventArgs { Button = 0 });
            await cut.FindAll(Item)[0].TriggerEventAsync("onpointermove", new PointerEventArgs { ClientX = 5 });
            Assert.Equal(1, startCount);
            await cut.FindAll(Item)[1].TriggerEventAsync("onpointerup", new PointerEventArgs { Button = 0 });

            Assert.Equal(0, dropCount);
            Assert.Equal(0, droppedCount);
            Assert.Equal(new[] { "A", "B" }, cut.FindAll("[data-testid='list-item-text']")
                .Select(item => item.TextContent).ToArray());
        }


        [Fact]
        public void Drag_NonPrimaryPointerDown_DoesNotCancelActiveDrag()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "A", "B" }));

            cut.FindAll(Item)[0].PointerDown(new PointerEventArgs { Button = 0, ClientX = 10, ClientY = 20 });
            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 15, ClientY = 20 });
            Assert.NotEmpty(cut.FindAll("[data-testid='list-drag-preview']"));

            cut.FindAll(Item)[1].PointerDown(new PointerEventArgs { Button = 2, ClientX = 20, ClientY = 20 });

            Assert.NotEmpty(cut.FindAll("[data-testid='list-drag-preview']"));
            Assert.Contains("e-list-item-dragging", cut.FindAll(Item)[0].ClassName);
        }


        [Fact]
        public void ControlledMultiple_ClickTogglesSelection()
        {
            var host = RenderComponent<ControlledSelectionHost>(parameters => parameters.Add(host => host.Initial, new[] { "A" }));
            host.FindAll(Item)[1].Click();
            Assert.Equal(1, host.Instance.BindCount);
            Assert.Equal("true", host.FindAll(Item)[0].GetAttribute("aria-selected"));
            Assert.Equal("true", host.FindAll(Item)[1].GetAttribute("aria-selected"));
            Assert.Contains("e-list-item-selected", host.FindAll(Item)[1].ClassName);
        }

        [Fact]
        public void Drag_WithoutValueField_MarksOnlyTheHeldItem()
        {
            var cut = RenderComponent<SfList<DragItem>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { new DragItem(1, "Apple"), new DragItem(2, "Banana") })
                .Add(list => list.TextSelector, item => item.Text)
                .Add(list => list.IconSelector, _ => "e-icons e-apple"));
            Assert.NotEqual(cut.FindAll(Item)[0].GetAttribute("data-key"), cut.FindAll(Item)[1].GetAttribute("data-key"));
            cut.FindAll(Item)[0].PointerDown(new PointerEventArgs { Button = 0 });
            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 10, ClientY = 10 });
            Assert.Contains("Apple", cut.Find("[data-testid='list-drag-preview']").TextContent, StringComparison.Ordinal);
            Assert.Contains("e-icons e-apple", cut.Find("[data-testid='list-drag-preview'] [data-testid='list-icon']").ClassName, StringComparison.Ordinal);
            Assert.Contains("e-list-item-dragging", cut.FindAll(Item)[0].ClassName);
            Assert.DoesNotContain("e-list-item-dragging", cut.FindAll(Item)[1].ClassName);
            cut.FindAll(Item)[1].PointerUp(new PointerEventArgs { Button = 0 });
            Assert.Equal("Banana", cut.FindAll("[data-testid='list-item-text']")[0].TextContent);
        }

        [Fact]
        public void Drag_DataBoundPreviewFollowsPointerAndClearsAfterDrop()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "A", "B" }));

            cut.FindAll(Item)[0].PointerDown(new PointerEventArgs { Button = 0, ClientX = 10, ClientY = 20 });
            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 15, ClientY = 20 });

            var preview = cut.Find("[data-testid='list-drag-preview']");
            Assert.Equal("A", preview.TextContent);
            Assert.Contains("left: 27px", preview.GetAttribute("style"), StringComparison.Ordinal);
            Assert.Contains("top: 32px", preview.GetAttribute("style"), StringComparison.Ordinal);
            Assert.Contains("pointer-events: none", preview.GetAttribute("style"), StringComparison.Ordinal);
            Assert.Contains("e-list-item-dragging", cut.FindAll(Item)[0].ClassName);
            Assert.Equal(new[] { "A", "B" }, cut.FindAll("[data-testid='list-item']:not(.e-list-drag-preview) [data-testid='list-item-text']").Select(item => item.TextContent).ToArray());

            cut.FindAll(Item)[1].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 30, ClientY = 40 });

            preview = cut.Find("[data-testid='list-drag-preview']");
            Assert.Contains("left: 42px", preview.GetAttribute("style"), StringComparison.Ordinal);
            Assert.Contains("top: 52px", preview.GetAttribute("style"), StringComparison.Ordinal);

            cut.FindAll(Item)[1].PointerUp(new PointerEventArgs { Button = 0 });

            Assert.Empty(cut.FindAll("[data-testid='list-drag-preview']"));
            Assert.Equal(new[] { "B", "A" }, cut.FindAll("[data-testid='list-item-text']").Select(item => item.TextContent).ToArray());
        }

        [Fact]
        public void KeyboardDrag_MovesTheFocusedItem()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "A", "B", "C" }));
            cut.Find("[data-testid='list-root']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown", AltKey = true });
            Assert.Empty(cut.FindAll("[data-testid='list-drag-preview']"));
            Assert.Equal(new[] { "B", "A", "C" }, cut.FindAll("[data-testid='list-item-text']").Select(node => node.TextContent).ToArray());
        }








        [Fact]
        public void Hover_UsesPointerAndHoverToken()
        {
            string sheet = File.ReadAllText(Path.Combine(FindRepoRoot(), "src", "Components", "Lists", "SfList.razor.css"));
            Assert.Contains(".e-list-item:hover", sheet, StringComparison.Ordinal);
            Assert.Contains("cursor: pointer", sheet, StringComparison.Ordinal);
            Assert.Contains("--e-list-hover-bg", sheet, StringComparison.Ordinal);
            Assert.Contains("cursor: default", sheet, StringComparison.Ordinal);
            Assert.Contains(".e-list-drag-active", sheet, StringComparison.Ordinal);
            Assert.Contains("user-select: none", sheet, StringComparison.Ordinal);
        }

        [Fact]
        public void Theme_AllListVariablesResolveToListOrToolkitTokens()
        {
            string listStyles = Path.Combine(FindRepoRoot(), "src", "Components", "Lists");
            string[] listStylesheets = Directory.GetFiles(listStyles, "*.razor.css");
            string listCss = string.Join(Environment.NewLine, listStylesheets.Select(File.ReadAllText));
            string themePayload = File.ReadAllText(Path.Combine(FindRepoRoot(), "src", "Base", "SfThemeRoot.Payload.cs"));
            string[] listSources = Directory.GetFiles(listStyles, "*.razor")
                .Concat(Directory.GetFiles(listStyles, "*.cs"))
                .ToArray();
            string listMarkupAndCode = string.Join(Environment.NewLine, listSources.Select(File.ReadAllText));
            var declaredVariables = Regex.Matches(listCss + Environment.NewLine + themePayload + Environment.NewLine + listMarkupAndCode, @"(--[\w-]+)\s*:")
                .Select(match => match.Groups[1].Value)
                .ToHashSet(StringComparer.Ordinal);
            string[] unresolvedVariables = Regex.Matches(listCss, @"var\(\s*(--[\w-]+)")
                .Select(match => match.Groups[1].Value)
                .Where(variable => !declaredVariables.Contains(variable))
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            Assert.NotEmpty(listStylesheets);
            Assert.True(unresolvedVariables.Length == 0,
                $"List stylesheet variables must be declared by List CSS or SfThemeRoot.Payload.cs: {string.Join(", ", unresolvedVariables)}");

            string sfListCss = File.ReadAllText(Path.Combine(listStyles, "SfList.razor.css"));
            Match rootRule = Regex.Match(sfListCss, @"(?s)\.e-list\s*\{(?<declarations>.*?)\}");
            Assert.True(rootRule.Success, "SfList CSS must declare its root .e-list rule.");
            Assert.DoesNotContain("--e-list-indent-level: 0;", rootRule.Groups["declarations"].Value, StringComparison.Ordinal);
            Assert.Contains(".e-list-nested", sfListCss, StringComparison.Ordinal);

            string[] themeAliases =
            [
                "--e-list-theme-surface: var(--color-sf-content-bg-color-alt1, #fff)",
                "--e-list-theme-surface-alt: var(--color-sf-content-bg-color-alt2, #f5f5f5)",
                "--e-list-theme-text: var(--color-sf-content-text-color, #242424)",
                "--e-list-theme-secondary-text: var(--color-sf-content-text-color-alt2, #616161)",
                "--e-list-theme-border: var(--color-sf-border, #d1d1d1)",
                "--e-list-theme-hover-bg: var(--color-sf-content-bg-color-hover, #f0f0f0)",
                "--e-list-theme-selected-bg: var(--color-sf-content-bg-color-selected, #e6e6e6)",
                "--e-list-theme-selected-color: var(--color-sf-content-text-color-selected, #242424)",
                "--e-list-theme-primary: var(--color-sf-primary, #0f6cbd)"
            ];
            foreach (string alias in themeAliases)
            {
                Assert.Contains(alias, listCss, StringComparison.Ordinal);
            }

            Match itemRule = Regex.Match(sfListCss, @"(?s)\.e-list-item,\s*::deep \.e-list-item\s*\{(?<declarations>.*?)\}");
            Assert.True(itemRule.Success, "SfList CSS must declare its item styles.");
            Assert.Contains("min-height: var(--e-list-item-min-height, 44px);", itemRule.Groups["declarations"].Value, StringComparison.Ordinal);
            Assert.Contains("padding: var(--e-list-item-padding, 0.5rem 0.75rem);", itemRule.Groups["declarations"].Value, StringComparison.Ordinal);

            Match denseRule = Regex.Match(sfListCss, @"(?s)\.e-list-dense\s*\{(?<declarations>.*?)\}");
            Assert.True(denseRule.Success, "SfList CSS must declare its Dense overrides.");
            Assert.Contains("--e-list-item-min-height: 32px;", denseRule.Groups["declarations"].Value, StringComparison.Ordinal);
            Assert.Contains("--e-list-item-padding: 0.25rem 0.75rem;", denseRule.Groups["declarations"].Value, StringComparison.Ordinal);
            Assert.Contains("@media (forced-colors: active)", listCss, StringComparison.Ordinal);
        }


        [Fact]
        public void Click_DoesNotMarkEveryItemAsDropTarget()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.DataSource, new[] { "A", "B" }));
            cut.FindAll(Item)[0].Click();
            Assert.DoesNotContain(cut.FindAll(Item), item => item.ClassName.Contains("e-list-item-drop-target", StringComparison.Ordinal));
        }

        private static string FindRepoRoot()
        {
            DirectoryInfo? directory = new(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "src", "Syncfusion.Blazor.Toolkit.csproj")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root was not found.");
        }

        [Fact]
        public void Comparer_MatchesItemsWithoutKeySelector()
        {
            var first = new Person("Ada");
            var same = new Person("Ada");
            var cut = RenderComponent<SfList<Person>>(parameters => parameters
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, new[] { first, new Person("Grace") })
                .Add(list => list.TextSelector, item => item.Name)
                .Add(list => list.Comparer, new NameComparer())
                .Add(list => list.SelectedValue, same));
            Assert.Equal("true", cut.FindAll(Item)[0].GetAttribute("aria-selected"));
        }

        [Fact]
        public void SortOrder_ReordersWhileFilteringQueryUnchanged()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.Query, "a")
                .Add(list => list.DataSource, new[] { "beta", "alpha", "gamma" }));
            Assert.Equal("beta", cut.FindAll("[data-testid='list-item-text']")[0].TextContent);
            cut.SetParametersAndRender(parameters => parameters.Add(list => list.SortOrder, ListSortOrder.Ascending));
            Assert.Equal(new[] { "alpha", "beta", "gamma" }, cut.FindAll("[data-testid='list-item-text']").Select(node => node.TextContent).ToArray());
        }



        [Fact]
        public void Drag_SetsDraggingAndDropTargetClasses()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "A", "B" }));
            cut.FindAll(Item)[0].PointerDown(new PointerEventArgs { Button = 0 });
            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 10, ClientY = 10 });
            Assert.Contains("e-list-item-dragging", cut.FindAll(Item)[0].ClassName);
            cut.FindAll(Item)[1].PointerUp(new PointerEventArgs { Button = 0 });
            Assert.Equal("B", cut.FindAll("[data-testid='list-item-text']")[0].TextContent);
        }

        [Fact]
        public void Drag_DataBound_LiveTargetAndRootCleanup()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "A", "B" }));

            cut.FindAll(Item)[0].PointerDown(new PointerEventArgs { Button = 0 });
            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 10, ClientY = 10 });

            Assert.Contains("e-list-drag-active", cut.Find(Root).ClassName);
            Assert.Contains("e-list-item-dragging", cut.FindAll(Item)[0].ClassName);
            cut.FindAll(Item)[1].TriggerEvent("onpointermove", new PointerEventArgs());
            Assert.Contains("e-list-item-dragging", cut.FindAll(Item)[0].ClassName);
            Assert.Contains("e-list-item-drop-target", cut.FindAll(Item)[1].ClassName);

            cut.Find(Root).TriggerEvent("onpointercancel", new PointerEventArgs());
            Assert.DoesNotContain("e-list-drag-active", cut.Find(Root).ClassName);
            Assert.DoesNotContain(cut.FindAll(Item), item => item.ClassName.Contains("e-list-item-dragging", StringComparison.Ordinal));
            Assert.DoesNotContain(cut.FindAll(Item), item => item.ClassName.Contains("e-list-item-drop-target", StringComparison.Ordinal));
        }

        [Fact]
        public void Drag_CanceledDrop_ClearsTransientClasses()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.DragStart, EventCallback.Factory.Create<ListDragStartEventArgs<string>>(this, args =>
                {
                    args.Cancel = true;
                    return Task.CompletedTask;
                })));

            cut.FindAll(Item)[0].PointerDown(new PointerEventArgs { Button = 0 });
            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 10, ClientY = 10 });
            cut.FindAll(Item)[1].TriggerEvent("onpointermove", new PointerEventArgs());
            cut.FindAll(Item)[1].PointerUp(new PointerEventArgs { Button = 0 });

            Assert.Empty(cut.FindAll("[data-testid='list-drag-preview']"));
            Assert.DoesNotContain("e-list-drag-active", cut.Find(Root).ClassName);
            Assert.DoesNotContain(cut.FindAll(Item), item => item.ClassName.Contains("e-list-item-dragging", StringComparison.Ordinal));
            Assert.DoesNotContain(cut.FindAll(Item), item => item.ClassName.Contains("e-list-item-drop-target", StringComparison.Ordinal));
            Assert.Equal(new[] { "A", "B" }, cut.FindAll("[data-testid='list-item-text']").Select(item => item.TextContent).ToArray());
        }

        [Fact]
        public void Drag_CanceledOnDrop_ClearsTransientClasses()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "A", "B" })
                .Add(list => list.OnDrop, EventCallback.Factory.Create<ListDropEventArgs<string>>(this, args =>
                {
                    args.Cancel = true;
                    return Task.CompletedTask;
                })));

            cut.FindAll(Item)[0].PointerDown(new PointerEventArgs { Button = 0 });
            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 10, ClientY = 10 });
            cut.FindAll(Item)[1].TriggerEvent("onpointermove", new PointerEventArgs());
            cut.FindAll(Item)[1].PointerUp(new PointerEventArgs { Button = 0 });

            Assert.Empty(cut.FindAll("[data-testid='list-drag-preview']"));
            Assert.DoesNotContain("e-list-drag-active", cut.Find(Root).ClassName);
            Assert.DoesNotContain(cut.FindAll(Item), item => item.ClassName.Contains("e-list-item-dragging", StringComparison.Ordinal));
            Assert.DoesNotContain(cut.FindAll(Item), item => item.ClassName.Contains("e-list-item-drop-target", StringComparison.Ordinal));
            Assert.Equal(new[] { "A", "B" }, cut.FindAll("[data-testid='list-item-text']").Select(item => item.TextContent).ToArray());
        }

        [Fact]
        public void Drag_DisabledHoverTarget_ClearsPreviousTarget()
        {
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "A", "B", "C" })
                .Add(list => list.DisabledSelector, item => item == "C"));

            cut.FindAll(Item)[0].PointerDown(new PointerEventArgs { Button = 0 });
            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 10, ClientY = 10 });
            cut.FindAll(Item)[1].TriggerEvent("onpointermove", new PointerEventArgs());
            Assert.Contains("e-list-item-drop-target", cut.FindAll(Item)[1].ClassName);

            cut.FindAll(Item)[2].TriggerEvent("onpointermove", new PointerEventArgs());

            Assert.Contains("e-list-item-dragging", cut.FindAll(Item)[0].ClassName);
            Assert.DoesNotContain(cut.FindAll(Item), item => item.ClassName.Contains("e-list-item-drop-target", StringComparison.Ordinal));
        }


        [Fact]
        public void Drag_GroupedTemplate_LiveTargetPreservesRendering()
        {
            var cut = RenderComponent<SfList<GroupedDragRow>>(parameters => parameters
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { new GroupedDragRow("A", "G1"), new GroupedDragRow("B", "G2") })
                .Add(list => list.TextSelector, row => row.Name)
                .Add(list => list.GroupSelector, row => row.Group)
                .Add(list => list.ItemTemplate, row => builder =>
                {
                    builder.OpenElement(0, "strong");
                    builder.AddContent(1, row.Name);
                    builder.CloseElement();
                }));

            cut.FindAll(Item)[0].PointerDown(new PointerEventArgs { Button = 0 });
            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 10, ClientY = 10 });
            cut.FindAll(Item)[1].TriggerEvent("onpointermove", new PointerEventArgs());
            var preview = cut.Find("[data-testid='list-drag-preview']");
            Assert.Equal("A", preview.TextContent);
            Assert.Equal("A", preview.QuerySelector("strong")?.TextContent);
            Assert.Contains("e-list-item-dragging", cut.FindAll(Item)[0].ClassName);
            Assert.Contains("e-list-item-drop-target", cut.FindAll(Item)[1].ClassName);
            Assert.NotEmpty(cut.FindAll("strong"));

            cut.FindAll(Item)[1].PointerUp(new PointerEventArgs { Button = 0 });
            Assert.Empty(cut.FindAll("[data-testid='list-drag-preview']"));
            Assert.Equal(new[] { "A", "B" }, cut.FindAll("strong").Select(node => node.TextContent).ToArray());
        }

        [Fact]
        public void Drag_FilteringEnabled_ReordersVisibleItemsAndRaisesCallbacks()
        {
            var callbacks = new List<string>();
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.DataSource, new[] { "A", "B", "C" })
                .Add(list => list.DragStart, _ => callbacks.Add("start"))
                .Add(list => list.OnDrop, _ => callbacks.Add("drop"))
                .Add(list => list.Dropped, _ => callbacks.Add("dropped")));

            cut.FindAll(Item)[0].PointerDown(new PointerEventArgs { Button = 0 });
            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 10, ClientY = 10 });
            cut.FindAll(Item)[2].PointerUp(new PointerEventArgs { Button = 0 });

            Assert.Equal(new[] { "start", "drop", "dropped" }, callbacks);
            Assert.Equal(new[] { "B", "C", "A" },
                cut.FindAll("[data-testid='list-item-text']").Select(node => node.TextContent).ToArray());
        }

        [Fact]
        public void Drag_FilteringWithCustomResult_PreservesItemsWithoutRepeatingFiltering()
        {
            int filteringCalls = 0;
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.AllowFiltering, true)
                .Add(list => list.AllowDragAndDrop, true)
                .Add(list => list.Query, "al")
                .Add(list => list.DataSource, new[] { "Alpha", "Alpine", "Beta" })
                .Add(list => list.Filtering, EventCallback.Factory.Create<ListFilteringEventArgs<string>>(this, args =>
                {
                    filteringCalls++;
                    args.Result = new[] { "Alpha", "Alpine" };
                    return Task.CompletedTask;
                })));

            cut.WaitForAssertion(() => Assert.Equal(new[] { "Alpha", "Alpine" },
                cut.FindAll("[data-testid='list-item-text']").Select(node => node.TextContent).ToArray()));
            int initialFilteringCalls = filteringCalls;

            cut.FindAll(Item)[0].PointerDown(new PointerEventArgs { Button = 0 });
            cut.FindAll(Item)[0].TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 10, ClientY = 10 });
            cut.FindAll(Item)[1].PointerUp(new PointerEventArgs { Button = 0 });

            Assert.Equal(initialFilteringCalls, filteringCalls);
            Assert.Equal(new[] { "Alpine", "Alpha" },
                cut.FindAll("[data-testid='list-item-text']").Select(node => node.TextContent).ToArray());
        }

        [Fact]
        public void Virtualized_UsesVirtualizeAndKeepsSelectedKey()
        {
            string[] source = [.. Enumerable.Range(0, 80).Select(index => "Item " + index)];
            var cut = RenderComponent<SfList<string>>(parameters => parameters
                .Add(list => list.EnableVirtualization, true)
                .Add(list => list.Height, "240px")
                .Add(list => list.SelectionMode, ListSelectionMode.Single)
                .Add(list => list.DataSource, source)
                .Add(list => list.SelectedValue, "Item 70"));
            Assert.Contains("translateY", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("e-list-item-selected", cut.Markup, StringComparison.Ordinal);
        }

        public sealed record Person(string Name);

        public sealed record GroupedDragRow(string Name, string Group);

        public sealed class DragItem
        {
            public DragItem(int id, string text)
            {
                Id = id;
                Text = text;
            }

            public int Id { get; }

            public string Text { get; }

            public override string ToString() => nameof(DragItem);
        }






        private sealed class NameComparer : IEqualityComparer<Person>, IEqualityComparer
        {
            public bool Equals(Person? x, Person? y) => string.Equals(x?.Name, y?.Name, StringComparison.Ordinal);

            public int GetHashCode(Person obj) => obj.Name.GetHashCode(StringComparison.Ordinal);

            bool IEqualityComparer.Equals(object? x, object? y) => Equals(x as Person, y as Person);

            int IEqualityComparer.GetHashCode(object obj) => obj is Person person ? GetHashCode(person) : 0;
        }

    }
}
