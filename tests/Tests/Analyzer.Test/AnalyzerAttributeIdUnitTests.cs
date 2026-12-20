using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Proxar.ServiceCore;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Analyzer.Test
{


    public abstract class AnalyzerAttributeIdUnitTests : AnalyzerUnitTestBase
    {
        protected abstract DiagnosticDescriptor RuleRangeError { get; }
        protected abstract DiagnosticDescriptor RuleRepeatId { get; }
        protected abstract string AttributeName { get; }

        protected abstract int MinId { get; }
        protected abstract int MaxId { get; }
        protected abstract IEnumerable<int> InvalidIds { get; }
        protected abstract int AutoIdStart { get; }
        protected abstract int AutoIdEnd { get; }

        protected abstract Action<CustomTest> ExtInitAction { get; }
        protected abstract string InheritInterface { get; }


        private string MakeInheritInfo()
        {
            if (string.IsNullOrEmpty(InheritInterface))
            {
                return $"{typeof(ServiceBase).FullName}";
            }
            return $"{typeof(ServiceBase).FullName}, " + InheritInterface;
        }

        [TestMethod]
        public async Task Service_UseInvalidId_Error()
        {
            var code = new StringBuilder();
            code.AppendLine(@"
using Proxar.Abstractions.Service.Interfaces;
using Proxar.ServiceCore;
using Proxar.Abstractions.Service;
using Proxar.ServiceCore.Interfaces;

#pragma warning disable P1003
#pragma warning disable P1011
");
            foreach (var i in InvalidIds)
            {
                var mark = i.ToString().Replace("-", "_");
                var test = $@"
[|[{AttributeName}({i})]
internal partial class TestService_{mark}:{MakeInheritInfo()}
{{
}}|]


";
                code.AppendLine(test);
            }
            await VerifyAnalyzerAsync(code.ToString(), RuleRangeError, ExtInitAction);
        }

        [TestMethod]
        public async Task Service_IdRepeat_Error()
        {
            var test = $@"
using Proxar.Abstractions.Service.Interfaces;
using Proxar.ServiceCore;
using Proxar.ServiceCore.Interfaces;
using Proxar.Abstractions.Service;

[|[|[{AttributeName}(266)]
internal partial class TestService:{MakeInheritInfo()}
{{
}}|]|]


[|[|[{AttributeName}(266)]
internal partial class TestService2:{MakeInheritInfo()}
{{
}}|]|]
";
            await VerifyAnalyzerAsync(test, RuleRepeatId, ExtInitAction);
        }



        [TestMethod]
        public async Task Service_Auto_NotSameNamespace_ButSameName_NotError()
        {
            var test = $@"
using Proxar.Abstractions.Service.Interfaces;
using Proxar.ServiceCore;
using Proxar.ServiceCore.Interfaces;
using Proxar.Abstractions.Service;

namespace Test1
{{
    internal partial class TestService:{MakeInheritInfo()}
    {{
    }}
}}

namespace Test2
{{
    internal partial class TestService:{MakeInheritInfo()}
    {{
    }}
}}
";
            await VerifyAnalyzerAsync(test, RuleRepeatId, ExtInitAction);
        }

    }
}