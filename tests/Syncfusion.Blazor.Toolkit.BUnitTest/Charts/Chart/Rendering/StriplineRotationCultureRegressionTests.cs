using System.Globalization;
using System.Reflection;
using Syncfusion.Blazor.Toolkit;
using Syncfusion.Blazor.Toolkit.Charts.Internal;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Charts.Chart.Rendering
{
	public class StriplineRotationCultureRegressionTests
	{
		[Fact]
		public void StriplineTextRotation_UsesInvariantNumberInArabicCulture()
		{
			CultureInfo previousCulture = CultureInfo.CurrentCulture;
			try
			{
				var arabicCulture = (CultureInfo)CultureInfo.GetCultureInfo("ar-AE").Clone();
				var arabicNumberFormat = (NumberFormatInfo)arabicCulture.NumberFormat.Clone();
				arabicNumberFormat.NegativeSign = "\u061C-";
				arabicCulture.NumberFormat = arabicNumberFormat;
				Assert.Contains('\u061C', (-90d).ToString(arabicCulture));
				CultureInfo.CurrentCulture = arabicCulture;

				var renderer = new ChartStriplineRenderer
				{
					Stripline = new ChartStripline
					{
						Rotation = -90,
						Text = "شريط"
					}
				};
				SetPrivateField(renderer, "_axisRenderer", new ChartAxisRenderer());
				SetPrivateField(renderer, "_rect", new Rect(0, 0, 100, 20));
				InvokePrivateMethod(renderer, "CalculateStriplineTextOption", false);

				var textOptions = (List<TextOptions>)GetPrivateField(renderer, "_striplineText");
				TextOptions textOption = Assert.Single(textOptions);

				Assert.Equal("شريط", textOption.Text);
				Assert.StartsWith("rotate(-90,", textOption.Transform);
				Assert.DoesNotContain('\u061C', textOption.Transform);
			}
			finally
			{
				CultureInfo.CurrentCulture = previousCulture;
			}
		}

		private static object GetPrivateField(object instance, string name)
		{
			return instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(instance)!;
		}

		private static void SetPrivateField(object instance, string name, object value)
		{
			instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(instance, value);
		}

		private static void InvokePrivateMethod(object instance, string name, params object[] parameters)
		{
			instance.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(instance, parameters);
		}
	}
}