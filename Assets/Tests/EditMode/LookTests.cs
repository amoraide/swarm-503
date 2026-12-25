using System;
using DesignSystem;
using NUnit.Framework;
using Swarm.Game;
using UnityEngine;

/// <summary>Every choice in Settings must reach the game and stay readable.</summary>
public class LookTests
{
    private const int DarkDevice = 1 << 15;
    private const int ContrastDevice = 1 << 16;
    private const int MotionDevice = 1 << 17;

    [Test]
    public void WithoutAPanelTheDeviceDecides()
    {
        Look plain = Look.FromPage(0x7fff);
        Assert.That(plain.IsDark || plain.MoreContrast || plain.LessMotion || plain.SettingsOpen, Is.False);
        Assert.That(plain.TextScale, Is.EqualTo(1f));
        Look device = Look.FromPage(0x7fff | DarkDevice | ContrastDevice | MotionDevice);
        Assert.That(device.IsDark && device.MoreContrast && device.LessMotion, Is.True);
    }

    [Test]
    public void AChoiceWinsOverTheDevice()
    {
        Look look = Look.FromPage(
            Code(ThemeChoice.Light, ColorChoice.Orange, TextSizeChoice.ExtraLarge, ContrastChoice.More, MotionChoice.Less) | DarkDevice);
        Assert.That(look.IsDark, Is.False);
        Assert.That(look.Color, Is.EqualTo(ColorChoice.Orange));
        // Twice the size: browser zoom does not enlarge text drawn in the canvas.
        Assert.That(look.TextScale, Is.EqualTo(2f));
        Assert.That(look.PageScale, Is.EqualTo(1.3f), "the pause button matches the page's Settings button");
        Assert.That(look.MoreContrast && look.LessMotion, Is.True);
        Assert.That(Look.FromPage(Code(ThemeChoice.Dark, 0, TextSizeChoice.Normal, 0, 0)).IsDark, Is.True);
    }

    [Test]
    public void OtherTextSizesAreThoseOfTheWebsites(
        [Values(TextSizeChoice.ExtraSmall, TextSizeChoice.Small, TextSizeChoice.Normal, TextSizeChoice.Large)] TextSizeChoice size)
    {
        Look look = Look.FromPage(Code(0, 0, size, 0, 0));
        Assert.That(look.TextScale, Is.EqualTo(Shared.TextScales[(int)size]));
        Assert.That(look.PageScale, Is.EqualTo(look.TextScale));
    }

    [Test]
    public void TextIsReadableAndBugsAreNeverTheColourOfThePlayer(
        [Values] bool isDark,
        [Values] ColorChoice color,
        [Values] bool moreContrast)
    {
        var palette = new Palette(isDark, color, moreContrast);
        Assert.That(Contrast(palette.Ink, palette.Paper), Is.GreaterThanOrEqualTo(4.5f));
        Assert.That(Contrast(palette.Ink, palette.Surface), Is.GreaterThanOrEqualTo(4.5f));
        Color32[] bugs = { palette.Fast, palette.Tough, palette.Splitter, palette.Special };
        for (int i = 0; i < bugs.Length; i++)
        {
            Assert.That(Contrast(bugs[i], palette.Paper), Is.GreaterThanOrEqualTo(3f), $"bug {i} on paper");
            Assert.That(Distance(bugs[i], palette.Accent), Is.GreaterThan(0.12f), $"bug {i} and the player");
            for (int j = 0; j < i; j++)
            {
                Assert.That(Distance(bugs[i], bugs[j]), Is.GreaterThan(0.12f), $"bugs {i} and {j}");
            }
        }
    }

    [Test]
    public void TheDistanceCheckRejectsTheOldOrangeBug() =>
        Assert.That(Distance(new Color32(0xf0, 0xa3, 0x5e, 255), new Color32(0xff, 0x94, 0x47, 255)), Is.LessThan(0.12f));

    private static int Code(ThemeChoice theme, ColorChoice color, TextSizeChoice size, ContrastChoice contrast, MotionChoice motion) =>
        (int)theme | ((int)color << 3) | ((int)size << 6) | ((int)contrast << 9) | ((int)motion << 12);

    private static float Contrast(Color32 a, Color32 b)
    {
        float first = Luminance(a);
        float second = Luminance(b);
        return (Mathf.Max(first, second) + 0.05f) / (Mathf.Min(first, second) + 0.05f);
    }

    private static float Luminance(Color color)
    {
        Color linear = color.linear;
        return (0.2126f * linear.r) + (0.7152f * linear.g) + (0.0722f * linear.b);
    }

    // OKLab: equal distances look about equally different.
    private static float Distance(Color32 a, Color32 b) => (Lab(a) - Lab(b)).magnitude;

    private static Vector3 Lab(Color color)
    {
        Color rgb = color.linear;
        float l = Root((0.41222f * rgb.r) + (0.53633f * rgb.g) + (0.05145f * rgb.b));
        float m = Root((0.2119f * rgb.r) + (0.6807f * rgb.g) + (0.1074f * rgb.b));
        float s = Root((0.0883f * rgb.r) + (0.28172f * rgb.g) + (0.62998f * rgb.b));
        return new Vector3(
            (0.21045f * l) + (0.79362f * m) - (0.00407f * s),
            (1.978f * l) - (2.42859f * m) + (0.45059f * s),
            (0.0259f * l) + (0.78277f * m) - (0.80868f * s));
    }

    private static float Root(float value) => (float)Math.Pow(value, 1.0 / 3.0);
}
