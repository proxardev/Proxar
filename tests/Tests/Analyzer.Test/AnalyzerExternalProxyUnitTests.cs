using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Proxar.Abstractions.Service;
using Proxar.ServiceCore;
using Proxar.ServiceCore.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Analyzer.Test
{

    [TestClass]
    public class AnalyzerExternalProxyUnitTests : AnalyzerAttributeIdUnitTests
    {
        protected override DiagnosticDescriptor RuleRangeError => Rules.ErrorRule_1004;

        protected override DiagnosticDescriptor RuleRepeatId => Rules.ErrorRule_1003;

        protected override string AttributeName => nameof(ExternalProxyIdAttribute);

        protected override int MinId => ServiceConst.MinProxyId;

        protected override int MaxId => ServiceConst.MaxProxyId;

        protected override int AutoIdStart => ServiceConst.AutoProxyIdStart;

        protected override int AutoIdEnd => ServiceConst.AutoProxyIdEnd;

        protected override Action<CustomTest> ExtInitAction => (test) =>
        {
            string config = $@"is_global = true
build_property.{ServiceInfo.ModuleExternalProxyPreIdField} = 1";

            test.TestState.AnalyzerConfigFiles.Add(("/.globalconfig", config));
        };

        protected override IEnumerable<int> InvalidIds => GetInvalidIds();

        protected override string InheritInterface => nameof(IExternalService);

        private IEnumerable<int> GetInvalidIds()
        {
            var point = new List<int>()
            {
                ServiceConst.MinProxyId,
                ServiceConst.MaxProxyId,
                ServiceConst.AppointProxyIdStart,
                ServiceConst.AppointProxyIdEnd,
                ServiceConst.AutoProxyIdStart,
                ServiceConst.AutoProxyIdEnd,
            };
            return TestHelper.GetSequenceIds(point.Select(x => (x, 10)), x => x >= ServiceConst.AppointProxyIdStart && x <= ServiceConst.AppointProxyIdEnd);

        }

        [TestMethod]
        public async Task ExternalService_UseServiceExportAndNotDefineModuleId_Error()
        {
            var test = $@"
using Proxar.Abstractions.Service.Interfaces;
using Proxar.ServiceCore;
using Proxar.Abstractions.Service;

[|public partial class TestService:{typeof(ServiceBase).FullName},{typeof(IExternalService).FullName}
{{
}}|]

";

            Action<CustomTest> extInitAction = (test) =>
            {
                string config = $@"is_global = true
build_property.{ServiceInfo.ModuleExternalProxyPreIdField} = 1";

                test.TestState.AnalyzerConfigFiles.Add(("/.globalconfig", config));
            };
            await VerifyAnalyzerAsync(test, Rules.ErrorRule_1001);
        }
    }
}