using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ruya.Services.CloudStorage.Abstractions;

namespace Ruya.Services.CloudStorage.UnitTests;

[TestClass]
public class PathNormalizerTests
{
    [TestMethod]
    [DataRow(@"folder\subfolder\file.txt", "folder/subfolder/file.txt")]
    [DataRow("folder/subfolder/file.txt", "folder/subfolder/file.txt")]
    [DataRow(@"\folder\subfolder\file.txt", "folder/subfolder/file.txt")]
    [DataRow("/folder/subfolder/file.txt", "folder/subfolder/file.txt")]
    [DataRow(@"folder\\subfolder\\\file.txt", "folder/subfolder/file.txt")]
    [DataRow("folder//subfolder///file.txt", "folder/subfolder/file.txt")]
    [DataRow(@"folder\subfolder\", "folder/subfolder/")]
    [DataRow("folder/subfolder/", "folder/subfolder/")]
    [DataRow("", "")]
    [DataRow("/", "")]
    [DataRow(@"\", "")]
    [DataRow("///", "")]
    [DataRow(@"\\\", "")]
    public void ToCloudPath_PreservesReleasedNormalizationSemantics(
        string path,
        string expected)
    {
        Assert.AreEqual(expected, PathNormalizer.ToCloudPath(path));
    }

    [TestMethod]
    public void CombineCloudPath_PreservesFileNameAsOpaqueValue()
    {
        Assert.AreEqual(
            "folder/subfolder/file\\name.txt",
            PathNormalizer.CombineCloudPath(@"\folder\subfolder\", @"file\name.txt"));
    }

    [TestMethod]
    [DataRow(@"Passports\42.jpeg", "Passports/42.jpeg")]
    [DataRow(@"\folder\subfolder\file.txt", "folder/subfolder/file.txt")]
    [DataRow("folder/file.txt", "folder/file.txt")]
    public void NormalizeObjectKey_NormalizesValidPaths(string input, string expected)
    {
        Assert.AreEqual(expected, PathNormalizer.NormalizeObjectKey(input));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("/")]
    [DataRow(@"\")]
    [DataRow("///")]
    [DataRow(@"\\\")]
    public void NormalizeObjectKey_WithInvalidOrSeparatorOnlyPath_ThrowsArgumentException(string? input)
    {
        var ex = Assert.Throws<ArgumentException>(() => PathNormalizer.NormalizeObjectKey(input!));
        Assert.AreEqual("input", ex.ParamName);
    }

    [TestMethod]
    [DataRow(null, null)]
    [DataRow("", "")]
    [DataRow(@"Passports\", "Passports/")]
    [DataRow("documents/2024/", "documents/2024/")]
    public void NormalizePrefix_HandlesNullAndNormalizesSeparators(string? prefix, string? expected)
    {
        Assert.AreEqual(expected, PathNormalizer.NormalizePrefix(prefix));
    }
}
