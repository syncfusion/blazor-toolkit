using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Xunit;

namespace Syncfusion.Blazor.Toolkit.Tests.Popup
{
    /// <summary>
    /// Compatibility of the existing popup consumers and legacy popup types, and the Popup XML documentation
    /// (C-POPUP-005, C-POPUP-006, C-POPUP-008). The member lists come from src/PublicAPI.Shipped.txt, the baseline that
    /// the public-api-compat gate keeps equal to the built assembly.
    /// </summary>
    public class PopupCompatibilityTests
    {
        private const string Namespace = "Syncfusion.Blazor.Toolkit.";

        private static readonly Type[] Consumers =
        [
            typeof(SfDialog), typeof(SfTooltip), typeof(SfDatePicker<>), typeof(SfDateTimePicker<>), typeof(SfTimePicker<>),
        ];

        private static string FindRepositoryRoot()
        {
            DirectoryInfo? directory = new(AppContext.BaseDirectory);
            while (directory is not null &&
                   !File.Exists(Path.Combine(directory.FullName, "src", "Syncfusion.Blazor.Toolkit.csproj")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName
                ?? throw new DirectoryNotFoundException("Could not locate the repository root.");
        }

        private static string[] Baseline()
        {
            return File.ReadAllLines(Path.Combine(FindRepositoryRoot(), "src", "PublicAPI.Shipped.txt"));
        }

        /// <summary>The baseline's declared member names of a type: "property X", "method ShowAsync", "field None".</summary>
        private static string[] BaselineMembers(string[] baseline, string typeName)
        {
            string owner = Namespace + typeName + ".";
            List<string> names = [];
            foreach (string line in baseline.Select(l => l.Trim()))
            {
                string kind = line.Split(' ')[0];
                if (kind is "property" or "method" or "field" or "event" && MemberName(line, owner) is { } name)
                {
                    names.Add(kind + " " + name);
                }
            }

            return names.Distinct().OrderBy(n => n, StringComparer.Ordinal).ToArray();
        }

        private static string? MemberName(string line, string owner)
        {
            // A generic type is written with its parameters: Syncfusion.Blazor.Toolkit.SfDatePicker<TValue>.Value. The
            // owner is the last occurrence; an enum field also names its type as the field type first.
            string type = owner[..^1];
            int start = line.LastIndexOf(" " + type, StringComparison.Ordinal);
            if (start < 0)
            {
                return null;
            }

            string rest = line[(start + type.Length + 1)..];
            if (rest.StartsWith('<'))
            {
                int close = rest.IndexOf('>', StringComparison.Ordinal);
                rest = rest[(close + 1)..];
            }

            if (!rest.StartsWith('.'))
            {
                return null;
            }

            rest = rest[1..];
            int end = rest.IndexOfAny(['(', ' ', '<']);
            string name = end < 0 ? rest : rest[..end];
            return name.Contains('.', StringComparison.Ordinal) ? null : name;
        }

        private static string[] ReflectedMembers(Type type)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly;
            IEnumerable<string> properties = type.GetProperties(flags).Select(p => "property " + p.Name);
            IEnumerable<string> methods = type.GetMethods(flags).Where(m => !m.IsSpecialName).Select(m => "method " + m.Name);
            IEnumerable<string> fields = type.GetFields(flags).Select(f => "field " + f.Name);
            IEnumerable<string> events = type.GetEvents(flags).Select(e => "event " + e.Name);
            return properties.Concat(methods).Concat(fields).Concat(events)
                .Distinct().OrderBy(n => n, StringComparer.Ordinal).ToArray();
        }

        private static string BaselineName(Type type)
        {
            int tick = type.Name.IndexOf('`', StringComparison.Ordinal);
            return tick < 0 ? type.Name : type.Name[..tick];
        }

        [Fact(DisplayName = "C-POPUP-005 Dialog, Tooltip, DatePicker, DateTimePicker and TimePicker public members equal the shipped baseline")]
        public void Consumers_MatchBaseline()
        {
            string[] baseline = Baseline();
            foreach (Type consumer in Consumers)
            {
                string[] expected = BaselineMembers(baseline, BaselineName(consumer));
                Assert.NotEmpty(expected);
                Assert.Equal(expected, ReflectedMembers(consumer));
                Assert.False(typeof(SfPopup).IsAssignableFrom(consumer), consumer.Name + " must keep its own base type in V1");
            }
        }

        [Fact(DisplayName = "C-POPUP-008 PositionDataModel, CollisionType and TargetType keep their public shapes")]
        public void LegacyTypes_Unchanged()
        {
            string[] baseline = Baseline();
            foreach (Type type in new[] { typeof(PositionDataModel), typeof(CollisionType), typeof(TargetType) })
            {
                Assert.Equal(BaselineMembers(baseline, type.Name), ReflectedMembers(type));
            }

            Assert.Equal(["None=0", "Flip=1", "Fit=2"], Enum.GetValues<CollisionType>().Select(v => $"{v}={(int)v}"));
            Assert.Equal(["Relative=0", "Container=1"], Enum.GetValues<TargetType>().Select(v => $"{v}={(int)v}"));
            PositionDataModel model = new();
            Assert.Equal(string.Empty, model.X);
            Assert.Equal(string.Empty, model.Y);
            Assert.Equal(typeof(string), typeof(PositionDataModel).GetProperty(nameof(PositionDataModel.X))!.PropertyType);
            Assert.True(typeof(PositionDataModel).GetProperty(nameof(PositionDataModel.Y))!.CanWrite);
        }

        [Fact(DisplayName = "C-POPUP-006 Popup XML docs cover every public type, member and enum value, with resolved links")]
        public void XmlDocs_Complete()
        {
            string path = Path.ChangeExtension(typeof(SfPopup).Assembly.Location, ".xml");
            Assert.True(File.Exists(path), "the documentation file is generated");
            XElement doc = XElement.Load(path);
            Dictionary<string, XElement> members = doc.Descendants("member")
                .GroupBy(m => (string)m.Attribute("name")!)
                .ToDictionary(g => g.Key, g => g.First());

            Type[] popupTypes = typeof(SfPopup).Assembly.GetExportedTypes()
                .Where(t => t.Name.StartsWith("Popup", StringComparison.Ordinal) || t.Name.StartsWith("SfPopup", StringComparison.Ordinal))
                .ToArray();
            Assert.Contains(typeof(SfPopupHost), popupTypes);

            List<string> missing = [];
            foreach (Type type in popupTypes)
            {
                Check("T:" + type.FullName);
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly;
                if (type.IsEnum)
                {
                    foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
                    {
                        Check("F:" + type.FullName + "." + field.Name);
                    }

                    continue;
                }

                foreach (PropertyInfo property in type.GetProperties(flags))
                {
                    Check("P:" + type.FullName + "." + property.Name);
                }

                foreach (EventInfo @event in type.GetEvents(flags))
                {
                    Check("E:" + type.FullName + "." + @event.Name);
                }

                // Record members (ToString, Equals, GetHashCode, Deconstruct) are generated and carry no source docs.
                foreach (MethodInfo method in type.GetMethods(flags).Where(m => !m.IsSpecialName && m.GetCustomAttribute<CompilerGeneratedAttribute>() is null))
                {
                    string prefix = "M:" + type.FullName + "." + method.Name;
                    if (!members.Keys.Any(k => k == prefix || k.StartsWith(prefix + "(", StringComparison.Ordinal)))
                    {
                        missing.Add(prefix);
                    }
                }
            }

            Assert.True(missing.Count == 0, string.Join(Environment.NewLine, missing));

            // An unresolved cref is written with the "!:" prefix.
            string[] broken = members.Where(m => m.Key.Contains(".Popup", StringComparison.Ordinal) || m.Key.Contains(".SfPopup", StringComparison.Ordinal))
                .SelectMany(m => m.Value.Descendants().Attributes("cref").Select(a => m.Key + " -> " + a.Value))
                .Where(s => s.Contains("!:", StringComparison.Ordinal))
                .ToArray();
            Assert.Empty(broken);

            void Check(string id)
            {
                if (!members.TryGetValue(id, out XElement? member) || (string.IsNullOrWhiteSpace((string?)member.Element("summary")) && member.Element("inheritdoc") is null))
                {
                    missing.Add(id);
                }
            }
        }
    }
}
