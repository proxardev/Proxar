using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace Analyzer.Test
{
    public class CustomTest : CSharpAnalyzerTest<ServiceMethodDeclarationAnalyzer, DefaultVerifier>
    {
        private DiagnosticDescriptor diagnosticDescriptor;

        protected override string DefaultTestProjectName => "Analyzer.Test";

        public CustomTest(DiagnosticDescriptor diagnosticDescriptor)
        {
            this.diagnosticDescriptor = diagnosticDescriptor;
        }

        protected override DiagnosticDescriptor GetDefaultDiagnostic(DiagnosticAnalyzer[] analyzers)
        {
            return diagnosticDescriptor;
        }
    }
}