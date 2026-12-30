
using System.Globalization;
using System.Threading.Tasks;
using Syncfusion.Blazor.Toolkit.Charts.Internal;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Charts.Chart.Rendering
{
    public class SvgPathCultureRegressionTests
    {
        [Fact]
        public async Task LinePathDirection_UsesInvariantCoordinatesInArabicCulture()
        {
            CultureInfo previousCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-AE");

                await using var renderer = new TestLineSeriesRenderer();
                renderer.AppendLineDirection(5, 15, 6, 14);

                Assert.Equal("M 50 -50 L 60 -40 ", renderer.Path);
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
            }
        }

        private sealed class TestLineSeriesRenderer : LineSeriesRenderer
        {
            public TestLineSeriesRenderer()
            {
                XAxisRenderer = new ChartAxisRenderer { VisibleRange = new DoubleRange(0, 10) };
                YAxisRenderer = new ChartAxisRenderer { VisibleRange = new DoubleRange(0, 10) };
                XLength = 100;
                YLength = 100;
            }

            public string Path => Direction.ToString();

            public void AppendLineDirection(double firstX, double firstY, double secondX, double secondY)
            {
                GetLineDirection(firstX, firstY, secondX, secondY, false, "M");
            }
        }
    }
}