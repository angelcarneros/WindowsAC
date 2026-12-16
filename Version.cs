// Versión del exe cuando se compila con el csc de .NET Framework.
// Con «dotnet build» estos datos salen del .csproj, así que aquí se omiten.
#if !NET
using System.Reflection;

[assembly: AssemblyTitle("WindowsAC")]
[assembly: AssemblyProduct("WindowsAC")]
[assembly: AssemblyDescription("Limpia, optimiza y deshace: optimizador reversible para Windows 11")]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]
[assembly: AssemblyInformationalVersion("1.0.1")]
#endif
