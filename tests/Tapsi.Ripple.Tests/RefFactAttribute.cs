using System;
using System.Runtime.CompilerServices;
using Xunit;

namespace Tapsi.Ripple.Tests;

/// <summary>
/// Marks a test as the .NET counterpart of a reference case (TypeScript or Kotlin). The display name is
/// <c>[file NN] reference title</c>, taken from <c>ReferenceTitles</c>, which is generated from the reference
/// suites; <c>specs/002-add-dotnet-sdk/test-map.md</c> lists every case and <c>scripts/check-test-map.sh</c> verifies it.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class RefFactAttribute : FactAttribute
{
    public RefFactAttribute(
        string file,
        int number,
        [CallerFilePath] string? sourceFilePath = null,
        [CallerLineNumber] int sourceLineNumber = -1)
        : base(sourceFilePath, sourceLineNumber)
    {
        DisplayName = ReferenceTitles.Display(file, number);
    }
}
