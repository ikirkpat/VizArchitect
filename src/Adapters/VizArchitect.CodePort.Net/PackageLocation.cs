using System.Xml.Linq;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Works out which package an assembly came from, from where its file is: a NuGet package
/// (<c>…/&lt;id&gt;/&lt;version&gt;/lib/…</c>) or one of the platform's own reference packs
/// (<c>…/packs/&lt;pack&gt;/&lt;version&gt;/ref/…</c>), where each assembly is its own library. A
/// reference pack can also be restored into the NuGet package folder, like any package; it's told
/// apart there by the framework list every reference pack carries
/// (<c>&lt;version&gt;/data/FrameworkList.xml</c>).
/// </summary>
internal static class PackageLocation
{
  private const string PacksFolderName = "packs";
  private const string NuspecExtension = ".nuspec";
  private const string NuspecIdElementName = "id";
  private const string FrameworkListFolderName = "data";
  private const string FrameworkListFileName = "FrameworkList.xml";

  private static readonly string[] AssetFolderNames = { "lib", "ref", "runtimes" };

  /// <summary>
  /// The package an assembly file belongs to.
  /// </summary>
  /// <param name="assemblyPath">The full path of the referenced assembly file.</param>
  /// <param name="assemblyName">The assembly's name.</param>
  /// <param name="assemblyVersion">The assembly's version, used when the path says nothing.</param>
  public static PackageIdentity Of(string assemblyPath, string assemblyName, string assemblyVersion)
  {
    string[] folders = Path.GetDirectoryName(assemblyPath)!.Split(Path.DirectorySeparatorChar);
    int assetIndex = Array.FindLastIndex(folders, folder => AssetFolderNames.Contains(folder, StringComparer.OrdinalIgnoreCase));
    if (assetIndex < 2)
    {
      return new PackageIdentity(assemblyName, assemblyVersion, false);
    }

    string version = folders[assetIndex - 1];
    string packageFolder = string.Join(Path.DirectorySeparatorChar, folders.Take(assetIndex - 1));
    bool isInPacksFolder = assetIndex >= 3 && folders[assetIndex - 3] == PacksFolderName;
    if (isInPacksFolder || IsReferencePack(packageFolder, version))
    {
      return new PackageIdentity(assemblyName, version, true);
    }

    string name = NameFromNuspec(packageFolder, version) ?? folders[assetIndex - 2];
    return new PackageIdentity(name, version, false);
  }

  private static bool IsReferencePack(string packageFolder, string version)
  {
    string frameworkList = Path.Combine(packageFolder, version, FrameworkListFolderName, FrameworkListFileName);
    return File.Exists(frameworkList);
  }

  // A NuGet package folder is named in lower case; its .nuspec has the name as the author wrote it.
  private static string? NameFromNuspec(string packageFolder, string version)
  {
    string versionFolder = Path.Combine(packageFolder, version);
    if (!Directory.Exists(versionFolder))
    {
      return null;
    }

    string? nuspec = Directory.EnumerateFiles(versionFolder, "*" + NuspecExtension).FirstOrDefault();
    if (nuspec is null)
    {
      return null;
    }

    XDocument document = XDocument.Load(nuspec);
    XElement? id = document.Descendants().FirstOrDefault(element => element.Name.LocalName == NuspecIdElementName);
    return id?.Value;
  }
}

/// <summary>
/// A package's name, version and whether it's one of the platform's own libraries.
/// </summary>
internal sealed record PackageIdentity(string Name, string Version, bool IsPlatform)
{
  /// <summary>The package's key: <c>name@version</c> in lower case.</summary>
  public string Key => $"{Name}@{Version}".ToLowerInvariant();
}
