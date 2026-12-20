using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Proxar.Abstractions.Service;
using Proxar.ServiceCore;
using Proxar.ServiceCore.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Analyzer.Test
{

    [TestClass]
    public class AnalyzerKnownServiceUnitTests : AnalyzerAttributeIdUnitTests
    {
        protected override DiagnosticDescriptor RuleRangeError => Rules.ErrorRule_1012;

        protected override DiagnosticDescriptor RuleRepeatId => Rules.ErrorRule_1011;

        protected override string AttributeName => nameof(KnownServiceAttribute);

        protected override int MinId => ServiceConst.MinKnownServiceSequenceId;

        protected override int MaxId => ServiceConst.MaxKnownServiceSequenceId;

        protected override int AutoIdStart => ServiceConst.AutoKnownServiceSequenceIdStart;

        protected override int AutoIdEnd => ServiceConst.AutoKnownServiceSequenceIdEnd;

        protected override Action<CustomTest> ExtInitAction => null;

        //protected override IEnumerable<int> NotAllowIds
        //{


        //    get
        //    {
        //        var point = new List<int>()            {
        //        ServiceConst.MinKnownServiceSequenceId,
        //    };
        //        return GetSequenceIds(point.Select(x => (x, 3)), x => x >= ServiceConst.BusinessKnownServiceSequenceIdStart && x <= ServiceConst.BusinessKnownServiceSequenceIdEnd);
        //    }
        //}

        protected override IEnumerable<int> InvalidIds => GetInvalidIds();

        protected override string InheritInterface => nameof(IKnownService);

        private IEnumerable<int> GetInvalidIds()
        {
            var point = new List<int>()
            {
                ServiceConst.MinKnownServiceSequenceId,
                ServiceConst.MaxKnownServiceSequenceId,
                ServiceConst.BusinessKnownServiceSequenceIdStart,
                ServiceConst.BusinessKnownServiceSequenceIdEnd,
                ServiceConst.AutoKnownServiceSequenceIdStart,
                ServiceConst.AutoKnownServiceSequenceIdEnd,
            };
            return TestHelper.GetSequenceIds(point.Select(x => (x, 10)), x => x >= ServiceConst.BusinessKnownServiceSequenceIdStart && x <= ServiceConst.BusinessKnownServiceSequenceIdEnd);

        }
    }
}