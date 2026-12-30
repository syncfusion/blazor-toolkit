using System.Reflection;
using Syncfusion.Blazor.Toolkit;
using Syncfusion.Blazor.Toolkit.Charts.Internal;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Charts.Chart.Rendering
{
	public class CustomLegendWidthRegressionTests
	{
		[Fact]
		public void CustomLegendWidth_IsNotNegative_WhenLocationExceedsAvailableWidth()
		{
			// The renderer is not attached to a Blazor renderer, so it has no resources to dispose.
#pragma warning disable CA2000
			ChartLegendRenderer renderer = CreateRenderer(locationX: 400);
#pragma warning restore CA2000

			FinalizeLegendLocation(renderer, availableWidth: 256);

			Assert.Equal(0, renderer.LegendBounds.Width);
		}

		[Fact]
		public void CustomLegendWidth_IsPreserved_WhenLocationLeavesEnoughAvailableWidth()
		{
			// The renderer is not attached to a Blazor renderer, so it has no resources to dispose.
#pragma warning disable CA2000
			ChartLegendRenderer renderer = CreateRenderer(locationX: 40);
#pragma warning restore CA2000

			FinalizeLegendLocation(renderer, availableWidth: 256);

			Assert.Equal(100, renderer.LegendBounds.Width);
			Assert.Equal(40, renderer.LegendBounds.X);
			Assert.Equal(80, renderer.LegendBounds.Y);
		}

		private static ChartLegendRenderer CreateRenderer(double locationX)
		{
			// This unit test initializes component parameters directly to isolate the renderer's width calculation.
#pragma warning disable BL0005
			SfChart chart = new();
			ChartLegendRenderer renderer = new()
			{
				Owner = chart,
				Position = LegendPosition.Custom,
				LegendBounds = new Rect(0, 0, 100, 20),
				LegendSettings = new ChartLegendSettings
				{
					Position = LegendPosition.Custom,
					Location = new ChartLocation { X = locationX, Y = 80 },
					Border = new ChartLegendBorder { Width = 1 }
				}
			};
#pragma warning restore BL0005

			return renderer;
		}

		private static void FinalizeLegendLocation(ChartLegendRenderer renderer, double availableWidth)
		{
			MethodInfo? method = typeof(ChartLegendRenderer).GetMethod(
				"FinalizeLegendLocation",
				BindingFlags.Instance | BindingFlags.NonPublic);
			Assert.NotNull(method);

			method.Invoke(renderer, new object[]
			{
				new Rect(0, 0, availableWidth, 180),
				new Size(availableWidth, 180)
			});
		}
	}
}