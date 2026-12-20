using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Text;
using Microsoft.Extensions.DependencyModel;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading.Tasks;

namespace Analyzer.Test
{
    public class AnalyzerUnitTestBase
    {

        sealed class TestAnalyzerAssemblyLoader : IAnalyzerAssemblyLoader
        {
            public void AddDependencyLocation(string fullPath) { }
            public Assembly LoadFromPath(string fullPath) => Assembly.LoadFrom(fullPath);
        }

        static IEnumerable<string> GetDependencyPaths()
        {

            foreach (CompilationLibrary lib in DependencyContext.Default.CompileLibraries)
            {
                foreach (string path in lib.ResolveReferencePaths())
                {
                    yield return path;
                }
            }
        }
        static int GetTargetMajorVersion()
        {
            var asm = typeof(AnalyzerUnitTestBase).Assembly;
            var tfm = asm.GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkName ?? "";
            var m = System.Text.RegularExpressions.Regex.Match(tfm, @"Version=v(\d+)");
            return m.Success && int.TryParse(m.Groups[1].Value, out var v) ? v : 8;
        }

        static ReferenceAssemblies GetReferenceAssembliesFromCurrentRuntime()
        {
            int major = GetTargetMajorVersion();
            string tfm = $"net{major}.0";
            var ver = typeof(object).Assembly.GetName().Version!;
            return new ReferenceAssemblies(
                targetFramework: tfm,
                referenceAssemblyPackage: new PackageIdentity(
                    "Microsoft.NETCore.App.Ref", $"{ver.Major}.{ver.Minor}.{ver.Build}"),
                referenceAssemblyPath: System.IO.Path.Combine("ref", tfm));
        }

        static CSharpParseOptions GetCurrentParseOptions()
        {
            int ver = GetTargetMajorVersion();
            var symbols = new List<string> { "NET", "NETCOREAPP" };
            for (int i = 6; i <= ver; i++) symbols.Add($"NET{i}_0_OR_GREATER");
            symbols.Add($"NET{ver}_0");
            return ((CSharpParseOptions)CSharpParseOptions.Default)
                .WithLanguageVersion(LanguageVersion.Latest)
                .WithPreprocessorSymbols(symbols);
        }

        protected static async Task VerifyAnalyzerAsync(string source, DiagnosticDescriptor diagnosticDescriptor, Action<CustomTest> extInitAction = null)
        {
            var test = new CustomTest(diagnosticDescriptor)
            {
                ReferenceAssemblies = GetReferenceAssembliesFromCurrentRuntime(),

            };
            test.TestState.Sources.Add(SourceText.From(source));


            foreach (var path in GetDependencyPaths())
            {
                test.TestState.AdditionalReferences.Add(MetadataReference.CreateFromFile(path));
            }


            var genAssembly = typeof(ServiceInfo).Assembly; // 生成器所在程序集
            test.SolutionTransforms.Add((solution, projectId) =>
            {
                solution = solution.WithProjectParseOptions(projectId, GetCurrentParseOptions());
                var analyzerRef = new AnalyzerFileReference(genAssembly.Location, new TestAnalyzerAssemblyLoader());
                return solution.AddAnalyzerReferences(projectId, new[] { analyzerRef });
            });

            extInitAction?.Invoke(test);
            await test.RunAsync();
        }
    }
}