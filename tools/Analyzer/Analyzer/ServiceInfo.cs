/*
 * Copyright 2026 Proxar
 * SPDX-License-Identifier: Apache-2.0
 * 
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 * 
 *     http://www.apache.org/licenses/LICENSE-2.0
 * 
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */


using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Proxar.Abstractions.Service;
using Proxar.Abstractions.Service.Interfaces;
using Proxar.ServiceCore;
using Proxar.ServiceCore.Interfaces;
using ServiceDispatchMethodGenerator;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Analyzer
{
    public delegate bool TryGetServiceSpecialId(INamedTypeSymbol namedTypeSymbol, out int id);

    public class ServiceInfo
    {
        public static (int, int) ReservedProto = (ServiceConst.MinReservedProto, ServiceConst.MaxReservedProto);
        public static string ServiceMethodAttributeName => typeof(ServiceMethodAttribute).FullName;
        public static string ExternalProxyIdAttribute => typeof(ExternalProxyIdAttribute).FullName;
        public static string ModuleExternalProxyPreIdField = "ModuleExternalProxyPreId";
        public static string ExternalProxyIdField = "proxyId";
        public static string ServiceMethodExportAttribute => typeof(ServiceMethodExportAttribute).FullName;
        public static string ServiceMethodActionAttribute => typeof(ServiceMethodActionAttribute).FullName;
        public static string KnownServiceAttribute => typeof(KnownServiceAttribute).FullName;
        public static string IknownServiveFullName => typeof(IKnownService).FullName;
        public static string IExternalServiceFullName => typeof(IExternalService).FullName;
        public static string KnownServiceIdField => "sequence";
        public static string IServiceFullName => typeof(IService).FullName;
        public static string IServiceProxy => "IServiceProxy";
        public static string IExternalProxy => "IExternalProxy";

        public INamedTypeSymbol ServiceClassSymbol { get; set; }
        public SemanticModel SemanticModel { get; }
        public Compilation Compilation { get; }
        public ClassDeclarationSyntax ClassDeclarationSyntax { get; }

        public bool IsFramework;

        public bool IsService
        {
            get
            {
                return ServiceClassSymbol != null;
            }
        }


        public ServiceInfo(SyntaxNodeAnalysisContext context, ClassDeclarationSyntax classDeclarationSyntax)
        {
            SemanticModel = context.SemanticModel;
            Compilation = context.Compilation;
            this.TryInit(classDeclarationSyntax);
            if (!IsService)
            {
                return;
            }
            ClassDeclarationSyntax = classDeclarationSyntax;
        }

        public ServiceInfo(SemanticModel semanticModel, ClassDeclarationSyntax classDeclarationSyntax)
        {
            SemanticModel = semanticModel;
            Compilation = semanticModel.Compilation;
            this.TryInit(classDeclarationSyntax);
            if (!IsService)
            {
                return;
            }
            ClassDeclarationSyntax = classDeclarationSyntax;
        }

        private void TryInit(ClassDeclarationSyntax classDeclarationSyntax)
        {
            var serviceSymbol = SemanticModel.GetDeclaredSymbol(classDeclarationSyntax) as INamedTypeSymbol;
            if (serviceSymbol == null)
            {
                return;
            }
            if (!IsServiceClass(serviceSymbol))
            {
                return;
            }
            ServiceClassSymbol = serviceSymbol;
        }


        public string GetClassName()
        {
            return ClassDeclarationSyntax.Identifier.Text;
        }


        public string GetFullClassName()
        {
            return ServiceClassSymbol.GetDefaultFullName();
        }

        public List<string> GetUsings()
        {
            var root = ClassDeclarationSyntax.SyntaxTree.GetRoot();
            var usings = root.DescendantNodes()
                .OfType<UsingDirectiveSyntax>()
                .Select(u => u.ToString())
                .ToList();
            return usings;
        }

        public string GetUsingString()
        {
            var usings = GetUsings();
            return string.Join("\n", usings);
        }

        public string GetNamespace()
        {
            return ServiceClassSymbol.ContainingNamespace?.ToDisplayString();
        }

        public string GetNamespace(out bool isGlobal, string defaultIfGlobalName)
        {
            isGlobal = ServiceClassSymbol.ContainingNamespace.IsGlobalNamespace;
            if (isGlobal)
            {
                return defaultIfGlobalName;
            }
            return ServiceClassSymbol.ContainingNamespace?.ToDisplayString();
        }

        public string GetAccessibilityType()
        {
            var accessibility = ServiceClassSymbol.DeclaredAccessibility.ToString().ToLower();
            return accessibility;
        }

        public string GetConstProtoClassName()
        {
            return $"{ServiceClassSymbol.Name}_Proto";
        }

        public string GetEnumProtoClassName()
        {
            return $"{ServiceClassSymbol.Name}_Proto_Enum";
        }

        public string GetDirectParentProxyClassName(string mark)
        {
            return GetProxyClassName(ServiceClassSymbol.BaseType.Name, mark, ProxyCodeType.Class);
        }

        public string GetProxyName(ServiceProxyGenerationOptions options)
        {
            return GetProxyClassName(ServiceClassSymbol.Name, options.Prefix, options.ProxyCodeType);
        }

        public static string GetProxyClassName(string className, string mark, ProxyCodeType proxyCodeType)
        {
            if (mark.Count() != 0)
            {
                return $"{className}_{mark}Proxy{proxyCodeType.Mark()}";
            }
            return $"{className}Proxy{proxyCodeType.Mark()}";
        }

        public string GetInterfaceName()
        {
            return $"I{GetClassName()}";
        }

        public static string GetInterfaceName(string className)
        {
            return $"I{className}";
        }

        public bool IsServiceBaseClass()
        {
            var valid = ServiceClassSymbol.Interfaces.Any(x => x.ToDisplayString() == IServiceFullName);
            return valid;
        }



        public bool IsServiceClass(INamedTypeSymbol typeSymbol)
        {
            var valid = typeSymbol.AllInterfaces.Any(x => x.ToDisplayString() == IServiceFullName);
            return valid;
        }

        public bool IsKnownService()
        {
            var valid = ServiceClassSymbol.AllInterfaces.Any(x => x.ToDisplayString() == IknownServiveFullName);
            return valid;
        }

        public static bool IsReservedProto(int proto)
        {

            return ReservedProto.Item1 <= proto && proto <= ReservedProto.Item2;
        }

        public static bool IsReservedProto(IMethodSymbol methodSymbol)
        {
            return TryGetProto(methodSymbol, out var _);
        }

        public static string GetReservedProtoDescString()
        {
            return ReservedProto.ToString();
        }

        public static bool IsInvalidProto(int proto)
        {
            return proto < ServiceConst.MinServiceProto;
        }

        private static string GetDispatchFuncPrefix()
        {
            return "Dispatch_";
        }

        public bool IsProtoMethod(IMethodSymbol methodSymbol)
        {
            var proto = -1;
            var name = methodSymbol.Name;
            var succ = TryGetProtoByAttribute(methodSymbol, out proto);
            if (succ)
            {
                return true;
            }
            succ = TryGetProtoByMethodName(name, out proto);
            if (succ)
            {
                return true;
            }
            return false;
        }

        public static bool TryGetProto(IMethodSymbol methodSymbol, out int proto)
        {
            proto = -1;
            var name = methodSymbol.Name;
            var succ = TryGetProtoByAttribute(methodSymbol, out proto);
            if (succ)
            {
                return true;
            }
            succ = TryGetProtoByMethodName(name, out proto);
            if (succ)
            {
                return true;
            }
            return false;
        }

        public static bool IsAppointProto(IMethodSymbol methodSymbol)
        {
            var attr = methodSymbol.GetAttributes()
                .Where(a => a.AttributeClass.ToDisplayString() == ServiceMethodAttributeName)
                .FirstOrDefault();
            if (attr == null)
            {
                return false;
            }
            if (attr.ConstructorArguments.Length != 0)
            {
                return true;
            }
            return false;
        }

        public static bool TryGetProtoByAttribute(IMethodSymbol methodSymbol, out int proto)
        {
            proto = -1;
            var attr = methodSymbol.GetAttributes()
                .Where(a => a.AttributeClass.ToDisplayString() == ServiceMethodAttributeName)
                .FirstOrDefault();
            if (attr == null)
            {
                return false;
            }
            if (attr.ConstructorArguments.Length == 0)
            {
                var methodName = methodSymbol.Name;
                proto = Fnv1a32.HashToRange(methodName, ServiceConst.AutoServiceProtoStart, ServiceConst.AutoServiceProtoEnd);
                return true;
            }
            var arg = attr.ConstructorArguments[0];
            proto = (int)arg.Value;
            return true;
        }

        public static bool TryGetProtoByMethodName(string methodName, out int proto)
        {
            proto = -1;
            if (!methodName.StartsWith(GetDispatchFuncPrefix()))
            {
                return false;
            }
            var span = methodName.AsSpan();

            span = span.Slice(GetDispatchFuncPrefix().Length);
            int underscoreIndex = span.IndexOf('_');
            if (underscoreIndex == -1)
            {
                return false;
            }

            var numberSpan = span.Slice(0, underscoreIndex);
            var parseSucc = int.TryParse(numberSpan.ToString(), out proto);
            if (!parseSucc)
            {
                return false;
            }
            return true;
        }


        public List<IMethodSymbol> GetProtoMethodSymbols(int proto)
        {
            var methods = ServiceClassSymbol
                .GetMembers()
                .OfType<IMethodSymbol>()
                .Where(method => { var get = TryGetProto(method, out var x); return get && x == proto; })
                .ToList();
            return methods;
        }


        public List<IMethodSymbol> GetProtoMethodSymbols()
        {
            var methods = ServiceClassSymbol
                .GetMembers()
                .OfType<IMethodSymbol>()
                .Where(method => IsProtoMethod(method))
                .ToList();
            return methods;
        }

        public (string, string, int) ParseMethodNameProtoName(IMethodSymbol methodSymbol)
        {
            var succ = TryGetProtoByAttribute(methodSymbol, out var proto1);
            if (succ)
            {
                return (methodSymbol.Name, methodSymbol.Name, proto1);
            }
            var x = ParseMethodNameProtoName(methodSymbol.Name);
            var x2 = ParseMethodNameProtoName2(methodSymbol.Name);
            return (x.Item1, x2.Item1, x2.Item2);
        }

        private static (string, int) ParseMethodNameProtoName(string methodName)
        {
            var span = methodName.AsSpan();

            // 跳过 "Dispatch_"
            span = span.Slice(GetDispatchFuncPrefix().Length);
            int underscoreIndex = span.IndexOf('_');

            var numberSpan = span.Slice(0, underscoreIndex);
            var number = int.Parse(numberSpan.ToString());

            var descriptionSpan = span.Slice(underscoreIndex + 1);
            var proto = $"{descriptionSpan.ToString()}_{number}";
            return (proto, number);
        }

        private static (string, int) ParseMethodNameProtoName2(string methodName)
        {
            var span = methodName.AsSpan();

            // 跳过 "Dispatch_"
            span = span.Slice(GetDispatchFuncPrefix().Length);
            int underscoreIndex = span.IndexOf('_');

            var numberSpan = span.Slice(0, underscoreIndex);
            var number = int.Parse(numberSpan.ToString());

            var descriptionSpan = span.Slice(underscoreIndex + 1);
            var proto = $"Pro_{number}_{descriptionSpan.ToString()}";
            return (proto, number);
        }

        public bool IsExternalService()
        {
            var valid = ServiceClassSymbol.AllInterfaces.Any(x => x.ToDisplayString() == IExternalServiceFullName);
            return valid;
        }

        public bool TryGetSubExternalProxyId(out int id)
        {
            id = 0;
            if (!this.IsExternalService())
            {
                return false;
            }
            var succ = ServiceClassSymbol.TryGetSymbolAttrValue<int>(ServiceInfo.ExternalProxyIdAttribute, ServiceInfo.ExternalProxyIdField, out id);
            if (succ)
            {
                return true;
            }
            var autoStartId = ServiceConst.AutoProxyIdStart;
            var autoEndId = ServiceConst.AutoProxyIdEnd;
            id = Fnv1a32.HashToRange(ServiceClassSymbol.GetDefaultFullName(), autoStartId, autoEndId);
            return true;
        }

        public bool IsAppointExternalProxyId()
        {
            if (!this.IsExternalService())
            {
                return false;
            }
            return ServiceClassSymbol.GetAttributes()
                .Any(a => a.AttributeClass.ToDisplayString() == ExternalProxyIdAttribute);
        }

        public static bool TryGetSubExternalProxyIdFromClass(INamedTypeSymbol typeSymbol, out int id)
        {
            id = 0;
            if (typeSymbol == null)
            {
                return false;
            }

            var field = typeSymbol.GetMembers("SubExternalProxyId")
                .OfType<IFieldSymbol>()
                .FirstOrDefault(f =>
                    f.IsConst &&
                    f.Type.SpecialType == SpecialType.System_Int32 &&
                    f.DeclaredAccessibility == Accessibility.Public);

            if (!(field?.ConstantValue is int value))
            {
                return false;
            }
            id = value;
            return true;

        }

        /// <summary>
        /// 对于知名服务，自动生成知名服务序号。若有 <see cref="Proxar.ServiceCore.KnownServiceAttribute"/> 特性，优先获取特性标注的序号
        public bool TryGetKnownServiceSequence(out int sequenceId)
        {
            sequenceId = 0;
            if (!this.IsKnownService())
            {
                return false;
            }
            var succ = ServiceClassSymbol.TryGetSymbolAttrValue<int>(ServiceInfo.KnownServiceAttribute, ServiceInfo.KnownServiceIdField, out sequenceId);
            if (succ)
            {
                return true;
            }
            var autoStartId = ServiceConst.AutoKnownServiceSequenceIdStart;
            var autoEndId = ServiceConst.AutoKnownServiceSequenceIdEnd;
            if (IsFramework)
            {
                autoStartId = ServiceConst.FrameworkKnownServiceSequenceIdStart;
                autoEndId = ServiceConst.FrameworkKnownServiceSequenceIdEnd;
            }
            sequenceId = Fnv1a32.HashToRange(ServiceClassSymbol.GetDefaultFullName(), autoStartId, autoEndId);
            return true;
        }

        /// <summary>
        /// 尝试从类型上读取生成器固化的 KnownServiceSequenceId 常量。
        /// </summary>
        public static bool TryGetKnownServiceSequenceIdFromClass(INamedTypeSymbol typeSymbol, out int sequenceId)
        {
            sequenceId = 0;
            if (typeSymbol == null)
            {
                return false;
            }

            var field = typeSymbol.GetMembers("KnownServiceSequenceId")
                .OfType<IFieldSymbol>()
                .FirstOrDefault(f =>
                    f.IsConst &&
                    f.Type.SpecialType == SpecialType.System_Int32 &&
                    f.DeclaredAccessibility == Accessibility.Public);

            if (!(field?.ConstantValue is int value))
            {
                return false;
            }
            sequenceId = value;
            return true;

        }

        public bool IsAppointKnownServiceId()
        {
            if (!this.IsKnownService())
            {
                return false;
            }
            if (!ServiceClassSymbol.IsDefineAttrValue(ServiceInfo.KnownServiceAttribute))
            {
                return false;
            }
            return true;
        }

    }
}