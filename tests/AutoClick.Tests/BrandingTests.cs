using System.Reflection;
using System.Resources;
using AutoClick.App.ViewModels;

namespace AutoClick.Tests;

public sealed class BrandingTests
{
    [Fact]
    public void AppAssembly_HasMonkeClickerBranding()
    {
        var assembly = typeof(MainViewModel).Assembly;

        Assert.Equal("MonkeClicker", assembly.GetName().Name);
        var productAttr = assembly.GetCustomAttribute<AssemblyProductAttribute>();
        Assert.NotNull(productAttr);
        Assert.Equal("MonkeClicker", productAttr.Product);
    }

    [Fact]
    public void AppAssembly_EmbedsMonkeyLogoAndIconResources()
    {
        var assembly = typeof(MainViewModel).Assembly;
        var resourceName = assembly.GetName().Name + ".g.resources";
        using var stream = assembly.GetManifestResourceStream(resourceName);
        Assert.NotNull(stream);

        using var reader = new ResourceReader(stream);
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var enumerator = reader.GetEnumerator();
        while (enumerator.MoveNext())
        {
            if (enumerator.Key is string key)
            {
                keys.Add(key);
            }
        }

        Assert.Contains("assets/monke-logo.png", keys);
        Assert.Contains("assets/monke-icon.ico", keys);
    }
}

