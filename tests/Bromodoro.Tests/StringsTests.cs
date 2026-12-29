using System.Reflection;
using System.Text.RegularExpressions;
using Xunit;

namespace Bromodoro.Tests;

public class StringsTests
{
    public static TheoryData<string> Codes => [.. Strings.All.Select(s => s.Code)];

    [Theory]
    [MemberData(nameof(Codes))]
    public void EveryTextIsFilledInWithTheSamePlaceholdersAsEnglish(string code)
    {
        Strings english = Strings.All[0], other = Strings.All.Single(s => s.Code == code);
        foreach (PropertyInfo p in typeof(Strings).GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.PropertyType == typeof(string)))
        {
            string text = (string)p.GetValue(other)!;
            Assert.False(string.IsNullOrWhiteSpace(text), p.Name);
            Assert.True(Placeholders((string)p.GetValue(english)!).SetEquals(Placeholders(text)), $"{p.Name}: {text}");
        }
    }

    private static HashSet<string> Placeholders(string text) => [.. Regex.Matches(text, @"\{\d\}").Select(m => m.Value)];

    [Fact]
    public void UnknownLanguageFallsBackToEnglish()
    {
        Strings.Use("xx");
        Assert.Equal("en", Strings.Current.Code);
    }
}
