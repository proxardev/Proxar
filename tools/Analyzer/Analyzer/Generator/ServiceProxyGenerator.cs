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


using Analyzer;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using ServiceDispatchMethodGenerator;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public static partial class ServiceProxyClassGenerate
{
    public static void GenerateProxyClass(int moduleExternalProxyPreId, SourceProductionContext sourceProductionContext, ServiceInfo serviceInfo)
    {
        var options = new ServiceProxyGenerationOptions
        {
            Prefix = "",
            BaseInterfaceName = ServiceInfo.IServiceProxy,
            MessageInvokerFunc = "Service.GetMessageInvokerOrDefault(messageInvoker)",
            GeneralSpecialProxy = true
        };
        var (succ, sourceCode) = GenerateServiceProxyClass(serviceInfo, options);
        var fileName = $"{serviceInfo.GetNamespace().ToFileName()}.{serviceInfo.GetClassName().ToFileName()}_Proxy.g.cs";
        sourceProductionContext.AddSource(fileName, SourceText.From(sourceCode, Encoding.UTF8));

        GenerateExternalProxyClass(moduleExternalProxyPreId, sourceProductionContext, serviceInfo);
    }

    private static void GenerateExternalProxyClass(int moduleExternalProxyPreId, SourceProductionContext sourceProductionContext, ServiceInfo serviceInfo)
    {
        var options = new ServiceProxyGenerationOptions
        {
            Type = ServiceProxyGenerationType.ExternalProxy,
            Prefix = "External",
            BaseInterfaceName = ServiceInfo.IExternalProxy,
            GeneralSpecialProxy = false,
            MethodFilterAttribute = ServiceInfo.ServiceMethodExportAttribute,
            MessageInvoker = "MessageInvoker",
            MessageInvokerFunc = "Service.GetExternalMessageInvokerOrDefault(messageInvoker)",
            ModuleExternalProxyPreId = moduleExternalProxyPreId,
        };
        var (succ, sourceCode) = GenerateServiceProxyClass(serviceInfo, options);
        if (!succ)
        {
            return;
        }
        var fileName = $"{serviceInfo.GetNamespace().ToFileName()}.{serviceInfo.GetClassName().ToFileName()}_{options.Prefix}Proxy.g.cs";
        sourceProductionContext.AddSource(fileName, SourceText.From(sourceCode, Encoding.UTF8));
    }

    // 生成分部类代码
    private static (bool, string) GenerateServiceProxyClass(ServiceInfo serviceInfo, ServiceProxyGenerationOptions serviceProxyGenerationOptions)
    {
        var methods = serviceInfo.GetProtoMethodSymbols()
            .Where(x => serviceProxyGenerationOptions.MethodFilterAttribute == string.Empty || x.HasAttribute(serviceProxyGenerationOptions.MethodFilterAttribute))
            .ToList();
        var namespaceName = serviceInfo.GetNamespace(out var _, string.Empty);


        var usingInfo = serviceInfo.GetUsingString();
        var code = $@"
#nullable enable
using System;
using MessagePack;
using System.Collections.Generic;
using Proxar.ServiceCore;
using Proxar.ServiceCore.Rpc;
using Proxar.ServiceCore.Interfaces;
using Proxar.Tasks;

using System.Runtime.CompilerServices;



{(string.IsNullOrEmpty(namespaceName) ? "" : $"namespace {namespaceName} {{")}

{MakeServiceProxyInterface(serviceInfo, serviceProxyGenerationOptions)}

{MakeServiceProxy(serviceInfo, serviceProxyGenerationOptions)}

{(string.IsNullOrEmpty(namespaceName) ? "" : $"}}")}
";

        return (methods.Any(), code);
    }

    public static string GenerateProxyClassConstructionMethod(string proxyClassName, bool withBaseClass)
    {
        var baseClassConstructionStr = ":base(serviceId)";
        var baseClassConstructionStr2 = ":base(serviceId, messageInvoker)";
        if (!withBaseClass)
        {
            baseClassConstructionStr = "";
            baseClassConstructionStr2 = "";
        }
        var method = $@"

    /// <summary>
    /// 使用指定的服务 ID 初始化 <see cref=""{proxyClassName}""/> 的新实例。
    /// 消息发送器将使用 <see cref=""Service.MessageInvoker""/> 的默认实例。
    /// </summary>
    /// <remarks>
    /// </remarks>
    /// <param name=""serviceId"">目标服务的唯一标识符。</param>
    public {proxyClassName}(long serviceId){baseClassConstructionStr}
    {{
    }}

    /// <summary>
    /// 使用指定的服务 ID 和自定义 <see cref=""IMessageInvoker""/> 初始化 <see cref=""{proxyClassName}""/> 的新实例。
    /// </summary>
    /// <param name=""serviceId"">目标服务的唯一标识符。</param>
    /// <param name=""messageInvoker"">用于发送消息的自定义调用器。</param>
    public {proxyClassName}(long serviceId, IMessageInvoker messageInvoker){baseClassConstructionStr2}
    {{
    }}
";
        return method;
    }

    public static string GenerateProxyStructConstructionMethod(string proxyName)
    {
        var method = $@"

    /// <summary>
    /// 使用指定的服务 ID 初始化 <see cref=""{proxyName}""/> 的新实例。
    /// 消息发送器将使用 <see cref=""Service.MessageInvoker""/> 的默认实例。
    /// </summary>
    /// <remarks>
    /// </remarks>
    /// <param name=""serviceId"">目标服务的唯一标识符。</param>
    public {proxyName}(long serviceId)
    {{
        this.ServiceId = serviceId;
        this.messageInvoker = null!;
    }}

    /// <summary>
    /// 使用指定的服务 ID 和自定义 <see cref=""IMessageInvoker""/> 初始化 <see cref=""{proxyName}""/> 的新实例。
    /// </summary>
    /// <param name=""serviceId"">目标服务的唯一标识符。</param>
    /// <param name=""messageInvoker"">用于发送消息的自定义调用器。</param>
    public {proxyName}(long serviceId, IMessageInvoker messageInvoker)
    {{
        this.ServiceId = serviceId;
        this.messageInvoker = messageInvoker;
    }}
";
        return method;
    }

    public static string GenerateProxyConstructionMethod(ServiceInfo serviceInfo, ServiceProxyGenerationOptions serviceProxyGenerationOptions)
    {
        if (serviceInfo.IsServiceBaseClass())
        {
            return "";
        }
        var proxyClassName = serviceInfo.GetProxyName(serviceProxyGenerationOptions);

        return GenerateProxyClassConstructionMethod(proxyClassName, true);
    }

    public static string GenerateProxyRegister(ServiceInfo serviceInfo, ServiceProxyGenerationOptions serviceProxyGenerationOptions, string createActionName = "Create2")
    {
        if (serviceInfo.IsServiceBaseClass())
        {
            return "";
        }
        return ForceGenerateProxyRegister(serviceInfo, serviceProxyGenerationOptions, createActionName);
    }

    private static string ForceGenerateProxyRegister(ServiceInfo serviceInfo, ServiceProxyGenerationOptions serviceProxyGenerationOptions, string createActionName = "Create2")
    {
        var proxyName = serviceInfo.GetProxyName(serviceProxyGenerationOptions);

        var method = $@"
    [ModuleInitializer]
    internal static void {proxyName}Register()
    {{
        ProxyFactory<{proxyName}>.Register({createActionName});
        ProxyFactory<{proxyName}>.RegisterCreateWithInvoker({createActionName});
    }}
";
        return method;
    }

    public static string GenerateInheritClassName(ServiceInfo serviceInfo, ServiceProxyGenerationOptions serviceProxyGenerationOptions)
    {
        if (serviceInfo.IsServiceBaseClass())
        {
            return "";
        }

        var baseProxyClassName = serviceInfo.GetDirectParentProxyClassName(serviceProxyGenerationOptions.Prefix);
        return $": {baseProxyClassName}, {serviceProxyGenerationOptions.GetInterfaceName(serviceInfo)}";
    }

    public static string GenerateProxyCreateMethod(ServiceInfo serviceInfo, ServiceProxyGenerationOptions serviceProxyGenerationOptions)
    {
        if (serviceInfo.IsServiceBaseClass())
        {
            return "";
        }
        var proxyName = serviceInfo.GetProxyName(serviceProxyGenerationOptions);
        var method = $@"


    /// <summary>
    /// 代理创建方法，框架使用
    /// </summary>
    private new static {serviceProxyGenerationOptions.BaseInterfaceName} Create(long serviceId)
    {{
        return new {proxyName}(serviceId);
    }}

    /// <summary>
    /// 代理创建方法，框架使用
    /// </summary>
    private new static {serviceProxyGenerationOptions.BaseInterfaceName} Create(long serviceId, IMessageInvoker messageInvoker)
    {{
        return new {proxyName}(serviceId, messageInvoker);
    }}

    private static {proxyName} Create2(long serviceId)
    {{
        return new {proxyName}(serviceId);
    }}

    private static {proxyName} Create2(long serviceId, IMessageInvoker messageInvoker)
    {{
        return new {proxyName}(serviceId, messageInvoker);
    }}
";
        return method;
    }

    public static string GenerateProxyStructCreateMethod(ServiceInfo serviceInfo, ServiceProxyGenerationOptions serviceProxyGenerationOptions)
    {
        var proxyName = serviceInfo.GetProxyName(serviceProxyGenerationOptions);
        var method = $@"


    /// <summary>
    /// 代理创建方法，框架使用
    /// </summary>
    private static {proxyName} Create(long serviceId)
    {{
        return new {proxyName}(serviceId);
    }}

    /// <summary>
    /// 代理创建方法，框架使用
    /// </summary>
    private static {proxyName} Create(long serviceId, IMessageInvoker messageInvoker)
    {{
        return new {proxyName}(serviceId, messageInvoker);
    }}
";
        return method;
    }


    public static string MakeServiceProxyInterface(ServiceInfo serviceInfo, ServiceProxyGenerationOptions serviceProxyGenerationOptions)
    {
        var className = serviceInfo.GetClassName();
        var accessibility = serviceInfo.GetAccessibilityType();
        var methods = serviceInfo.GetProtoMethodSymbols()
            .Where(x => serviceProxyGenerationOptions.MethodFilterAttribute == string.Empty || x.HasAttribute(serviceProxyGenerationOptions.MethodFilterAttribute))
            .ToList();
        var proxyInterfaceMethod = string.Join("", methods.Select(x => MakeServiceDispatchMethodProxyIntf(className, x)));


        var interfaceName = serviceProxyGenerationOptions.GetInterfaceName(serviceInfo);



        var proxyInterfaceDeclaration = $@"
/// <summary>
/// <see cref=""{className}""/> 服务的协议接口，由源生成器自动生成。
/// 包含该服务所有标记为 <see cref=""{ServiceInfo.ServiceMethodAttributeName}""/> 的协议方法。
/// </summary>
/// <remarks>
/// 实现由代理类提供。
/// </remarks>
{accessibility} interface {interfaceName}: {serviceProxyGenerationOptions.BaseInterfaceName}
{{
{proxyInterfaceMethod}
}}


";
        return proxyInterfaceDeclaration;
    }
    /// <summary>
    /// 
    /// </summary>
    /// <param name="serviceInfo"></param>
    /// <param name="proxyOption"></param>
    /// <returns></returns>
    public static string MakeServiceProxy(ServiceInfo serviceInfo, ServiceProxyGenerationOptions proxyOption)
    {
        var className = serviceInfo.GetClassName();
        var accessibility = serviceInfo.GetAccessibilityType();
        var methods = serviceInfo.GetProtoMethodSymbols()
            .Where(x => proxyOption.MethodFilterAttribute == string.Empty || x.HasAttribute(proxyOption.MethodFilterAttribute))
            .ToList();
        var proxyMethod = string.Join("", methods.Select(x => MakeServiceDispatchMethodProxy(className, x, serviceProxyGenerationOptions: proxyOption)));

        proxyOption.ProxyCodeType = ProxyCodeType.Class;

        var proxyClassName = serviceInfo.GetProxyName(proxyOption);

        var inheritClassName = GenerateInheritClassName(serviceInfo, proxyOption);

        var specialServiceProxyInfo = "";
        if (proxyOption.GeneralSpecialProxy)
        {
            specialServiceProxyInfo = MakePartServiceProxy(serviceInfo, proxyOption);
        }

        var proxyIntfDeclaration = $@"

/// <summary>
/// <see cref=""{className}""/> 服务的代理类，由源生成器自动生成。
/// </summary>
{accessibility} partial class {proxyClassName}  {inheritClassName}
{{

{GenerateExternalProxyInfo(serviceInfo, proxyOption)}

{GenerateProxyConstructionMethod(serviceInfo, proxyOption)}


{GenerateProxyRegister(serviceInfo, proxyOption)}


{GenerateProxyCreateMethod(serviceInfo, proxyOption)}

{proxyMethod}

{specialServiceProxyInfo}

}}



";

        proxyOption.ProxyCodeType = ProxyCodeType.Struct;

        proxyIntfDeclaration = $@"
{proxyIntfDeclaration}

/// <summary>
/// <see cref=""{className}""/> 服务的代理结构体，由源生成器自动生成。
/// </summary>
{accessibility} partial struct {serviceInfo.GetProxyName(proxyOption)}:{proxyOption.GetInterfaceName(serviceInfo)}
{{

{GenerateExternalProxyInfo(serviceInfo, proxyOption)}

    /// <inheritdoc/>
    public long ServiceId {{ get; }}

    /// <inheritdoc/>
    public IMessageInvoker MessageInvoker => {proxyOption.MessageInvokerFunc};

    private IMessageInvoker messageInvoker {{ get; }}

    private ISecretService SecretService => Proxar.ServiceCore.SecretService.Instance;

    /// <summary>
    /// 获取代理的服务Id
    /// </summary>
    public long GetServiceId()
    {{
        return this.ServiceId;
    }}

{GenerateProxyStructConstructionMethod(serviceInfo.GetProxyName(proxyOption))}


{ForceGenerateProxyRegister(serviceInfo, proxyOption, "Create")}


{GenerateProxyStructCreateMethod(serviceInfo, proxyOption)}

{proxyMethod}

{specialServiceProxyInfo}

}}



";
        return proxyIntfDeclaration;
    }

    public static string GenerateExternalProxyInfo(ServiceInfo serviceInfo, ServiceProxyGenerationOptions proxyOption)
    {
        if (proxyOption.ModuleExternalProxyPreId <= 0)
        {
            var info2 = $@"
#pragma warning disable CS0108
    /// <summary>
    /// 供外部调用的服务，其代理的唯一标识符。不同集群（含客户端）唯一
    /// </summary>
    /// <remarks>
    /// 在外部代理中有效，内部代理中，只是一个占位字段。
    /// </remarks>
    public const  long ProxyId = 0;
    /// <summary>
    /// 供外部调用的服务，其代理的唯一标识符。在当前项目中，需唯一。
    /// </summary>
    /// <remarks>
    /// 在外部代理中有效，内部代理中，只是一个占位字段。
    /// </remarks>
    public const  long SubExternalProxyId = 0;
#pragma warning restore CS0108
";
            return info2;
        }
        if (!serviceInfo.TryGetSubExternalProxyId(out var subExternalProxyId))
        {
            var info2 = $@"
#pragma warning disable CS0108
    /// <summary>
    /// 供外部调用的服务，其代理的唯一标识符。不同集群（含客户端）唯一
    /// </summary>
    /// <remarks>
    /// 在外部代理中有效，内部代理中，只是一个占位字段。
    /// </remarks>
    public const  long ProxyId = 0;
    /// <summary>
    /// 供外部调用的服务，其代理的唯一标识符。在当前项目中，需唯一。
    /// </summary>
    /// <remarks>
    /// 在外部代理中有效，内部代理中，只是一个占位字段。
    /// </remarks>
    public const  long SubExternalProxyId = 0;
#pragma warning restore CS0108
";
            return info2;
        }
        var info = $@"
#pragma warning disable CS0108
    /// <summary>
    /// 供外部调用的服务，其代理的唯一标识符。不同集群（含客户端）唯一
    /// </summary>
    /// <remarks>
    /// 在外部代理中有效，内部代理中，只是一个占位字段。
    /// </remarks>
    public const  long ProxyId = {proxyOption.ModuleExternalProxyPreId} * 100000 + {subExternalProxyId};
    /// <summary>
    /// 供外部调用的服务，其代理的唯一标识符。在当前项目中，需唯一。
    /// </summary>
    /// <remarks>
    /// 在外部代理中有效，内部代理中，只是一个占位字段。
    /// </remarks>
    public const  long SubExternalProxyId = {subExternalProxyId};
#pragma warning restore CS0108
";
        return info;
    }

    public static string GenerateSpacilProxyConstructionMethod(string proxyClassName, string accessibility)
    {
        var method = $@"

    /// <summary>
    /// 使用指定的服务 ID 初始化 <see cref=""{proxyClassName}""/> 的新实例。
    /// </summary>
    /// <remarks>
    /// </remarks>
    /// <param name=""serviceId"">目标服务的唯一标识符。</param>
    /// <param name=""secretService""></param>
    {accessibility} {proxyClassName}(long serviceId, ISecretService secretService)
    {{
        this.SecretService = secretService;
        this.ServiceId = serviceId;
    }}
";
        return method;
    }

    public static string MakePartServiceProxy(ServiceInfo serviceInfo, ServiceProxyGenerationOptions serviceProxyGenerationOptions)
    {
        var className = serviceInfo.GetClassName();
        var accessibility = serviceInfo.GetAccessibilityType();

        var proxyClassName = serviceInfo.GetProxyName(serviceProxyGenerationOptions);
        var baseProxyClassName = serviceInfo.GetDirectParentProxyClassName(serviceProxyGenerationOptions.Prefix);

        var inheritClassName = GenerateInheritClassName(serviceInfo, serviceProxyGenerationOptions);

        var baseClass = $"{serviceInfo.ServiceClassSymbol.BaseType.Name}Proxy,";
        if (serviceInfo.IsServiceBaseClass())
        {
            baseClass = "";
        }
        var rawMethods = new List<IMethodSymbol>();
        var queue0Methods = new List<IMethodSymbol>();
        var queue0RawMethods = new List<IMethodSymbol>();
        foreach (var methodSymbol in serviceInfo.GetProtoMethodSymbols())
        {
            var raw = methodSymbol.IsProvideRawArgsProxy();
            var queue0 = methodSymbol.IsProvideQueue0ArgsProxy();
            if (raw && queue0)
            {
                queue0RawMethods.Add(methodSymbol);
            }
            if (raw)
            {
                rawMethods.Add(methodSymbol);
            }
            if (queue0)
            {
                queue0Methods.Add(methodSymbol);
            }
        }
        var proxyMethodDeclaration = $"// {serviceInfo.GetProtoMethodSymbols().Count} {queue0RawMethods.Count + rawMethods.Count + queue0Methods.Count}" +
            $"\n";
        if (rawMethods.Count > 0)
        {
            var proxyMethod2 = string.Join("",
                rawMethods.Select(x => MakeServiceDispatchMethodProxy(className, x, false, false, MethodTypeDef.Raw)));
            var rawStructName = $"{proxyClassName}_Raw";
            proxyMethodDeclaration += $@"
#pragma warning disable CS0108
    /// <summary>
    /// 获取用于发送不序列化（Raw）消息的内部结构体。使用其调用方法，调用方式不经过序列化，直接传递原始字节。
    /// </summary>
    public {proxyClassName}_Raw Raw => new(GetServiceId(), this.SecretService);
#pragma warning restore CS0108

    /// <summary>
    /// 封装了不序列化（Raw）发送语义的内部结构体。所有通过此结构体调用的方法都将以原始字节方式发送。
    /// </summary>
    {accessibility} struct {proxyClassName}_Raw
    {{
        private long ServiceId;
        private ISecretService SecretService;
{GenerateSpacilProxyConstructionMethod(rawStructName, accessibility)}

    {proxyMethod2}
    }}

";
        }
        if (queue0Methods.Count > 0)
        {
            var proxyMethod2 = string.Join("",
                queue0Methods.Select(x => MakeServiceDispatchMethodProxy(className, x, false, false, MethodTypeDef.Queue0)));

            var queue0StructName = $"{proxyClassName}_Queue0";
            proxyMethodDeclaration += $@"
#pragma warning disable CS0108

    /// <summary>
    /// 获取用于向0号队列（优先队列）发送消息的内部结构体。使用其调用方法，消息将被放入优先队列。
    /// </summary>
    public {proxyClassName}_Queue0 Queue0 => new(GetServiceId(), this.SecretService);
#pragma warning restore CS0108

    /// <summary>
    /// 封装了向0号队列（优先队列）发送语义的内部结构体。所有通过此结构体调用的方法都会优先处理。
    /// </summary>
    {accessibility} struct {proxyClassName}_Queue0
    {{
        private long ServiceId;
        private ISecretService SecretService;
{GenerateSpacilProxyConstructionMethod(queue0StructName, accessibility)}
    {proxyMethod2}
    }}

";
        }
        if (queue0RawMethods.Count > 0)
        {
            var proxyMethod2 = string.Join("",
                queue0RawMethods.Select(x => MakeServiceDispatchMethodProxy(className, x, false, false, MethodTypeDef.Queue0Raw)));

            var queue0RawStructName = $"{proxyClassName}_Queue0Raw";
            proxyMethodDeclaration += $@"
#pragma warning disable CS0108
    /// <summary>
    /// 获取用于向0号队列（优先队列）发送不序列化（Raw）消息的内部结构体。
    /// </summary>
    public {proxyClassName}_Queue0Raw Queue0Raw => new(GetServiceId(), this.SecretService);
#pragma warning restore CS0108

    /// <summary>
    /// 封装了向0号队列发送不序列化（Raw）消息语义的内部结构体。所有通过此结构体调用的方法都将以原始字节方式优先处理。
    /// </summary>
    {accessibility} struct {proxyClassName}_Queue0Raw
    {{
        private long ServiceId;
        private ISecretService SecretService;
{GenerateSpacilProxyConstructionMethod(queue0RawStructName, accessibility)}
    {proxyMethod2}
    }}

";
        }

        return proxyMethodDeclaration;
    }

    /// <summary>
    /// 生成方法，至少是internal的
    /// </summary>
    /// <param name="methodSymbol"></param>
    /// <returns></returns>
    public static Accessibility GenerateMethodAccessibility(IMethodSymbol methodSymbol)
    {

        var original = methodSymbol.DeclaredAccessibility;

        return original switch
        {
            Accessibility.Private => Accessibility.Internal,
            Accessibility.ProtectedAndInternal => Accessibility.Internal,
            _ => original
        };
    }

    public static string MakeServiceDispatchProxyMethodDeclarations(string className,
        IMethodSymbol methodSymbol, bool isInterface,
        bool appointServiceId = false,
        bool staticMethods = false)
    {
        var accessibility = GenerateMethodAccessibility(methodSymbol);
        var methodName = methodSymbol.Name;
        ServiceInfo.TryGetProto(methodSymbol, out var proto);
        var paramList = methodSymbol.Parameters
            .Select(x => $"{x.Type.ToDisplayString()} {x.Name}")
            .ToList();
        if (appointServiceId)
        {
            paramList.Insert(0, "long ServiceId");
        }
        var @params = string.Join(", ", paramList);
        var returnType = GetServiceDispatchProxyMethodReturnType(methodSymbol, isInterface);

        var staticMark = staticMethods ? " static" : "";

        var method = $@"

    /// <summary>
    /// <see cref=""{className}.{methodName}""/>
    /// </summary>
    public {staticMark} {returnType} {methodName}({@params})";
        //{accessibility.ToString().ToLower()}{staticMark} {returnType} {methodName}({@params})";

        return method;
    }

    public static string GetServiceDispatchProxyMethodReturnType(IMethodSymbol methodSymbol, bool isInterface = false)
    {
        if (methodSymbol.ReturnsVoid)
        {
            return "void";
        }
        var asyncMethodTag = "";
        if (isInterface)
        {
            asyncMethodTag = "";
        }
        if (!methodSymbol.IsAsync)
        {
            return $"{asyncMethodTag}ZFTask<{methodSymbol.ReturnType.ToDisplayString()}>";
        }
        var namedType = methodSymbol.ReturnType as INamedTypeSymbol;
        if (namedType != null && namedType.IsGenericType && namedType.ConstructedFrom.Name == "ZFTask")
        {
            return $"{asyncMethodTag}{methodSymbol.ReturnType.ToDisplayString()}";
        }
        return "void";
    }

    public static string MakeServiceDispatchMethodProxyIntf(string className, IMethodSymbol methodSymbol)
    {
        var declarations = MakeServiceDispatchProxyMethodDeclarations(className, methodSymbol, true);
        var method = $@"{declarations};";
        return method;
    }

    public static string MakeServiceDispatchMethodProxy(string className, IMethodSymbol methodSymbol,
        bool appointServiceId = false,
        bool staticMethod = false,
        MethodTypeDef methodType = MethodTypeDef.Normal, ServiceProxyGenerationOptions serviceProxyGenerationOptions = null)
    {
        var declarations = MakeServiceDispatchProxyMethodDeclarations(className, methodSymbol, false, appointServiceId, staticMethod);
        ServiceInfo.TryGetProto(methodSymbol, out var proto);
        var argsList = methodSymbol.Parameters
            .Select(x => $"{x.Name}").Prepend($"{proto}")
            .ToList();
        var args = string.Join(", ", argsList);
        var sendStatement = GetServiceDispatchMethodProxySendFunc(methodSymbol, methodType, out var isCall);
        var messageInvokerArgs = $"";
        if (methodType == MethodTypeDef.Normal)
        {
            messageInvokerArgs = $", MessageInvoker";
        }
        if (serviceProxyGenerationOptions != null && serviceProxyGenerationOptions.MessageInvoker != string.Empty)
        {
            messageInvokerArgs = $", {serviceProxyGenerationOptions.MessageInvoker}, ProxyId";
        }
        var setRpcContext = "";
        if (isCall)
        {
            setRpcContext = @$"RpcContext.Set(""{methodSymbol.ContainingNamespace}.{className}"",""{methodSymbol.Name}"");";
        }
        var method = $@"
    {declarations}
    {{
        {setRpcContext}
        {sendStatement}(ServiceId, {args}{messageInvokerArgs});
    }}
";
        return method;
    }

    public enum MethodTypeDef
    {
        Normal = 0,
        Raw = 2,
        Queue0 = 3,
        Queue0Raw = 4,
    }

    public static string GetServiceDispatchMethodProxySendFunc(IMethodSymbol methodSymbol, MethodTypeDef methodType, out bool isCall)
    {
        isCall = false;
        var send = "Send";
        var call = "Call";
        if (methodType == MethodTypeDef.Raw)
        {
            send = "SendRaw";
            call = "CallRaw";
        }
        else if (methodType == MethodTypeDef.Queue0)
        {
            send = "SendQueue0";
            call = "CallQueue0";
        }
        else if (methodType == MethodTypeDef.Queue0Raw)
        {
            send = "SendQueue0Raw";
            call = "CallQueue0Raw";
        }

        var returnType = methodSymbol.ReturnType.ToDisplayString();
        if (methodSymbol.ReturnsVoid)
        {
            return $"this.SecretService.{send}";
        }
        if (!methodSymbol.IsAsync)
        {
            isCall = true;
            return @$"return this.SecretService.Result<{returnType}>().{call}";
        }

        var namedType = methodSymbol.ReturnType as INamedTypeSymbol;
        if (!namedType.IsGenericType)
        {
            return $"this.SecretService.{send}";
        }
        isCall = true;
        returnType = namedType.TypeArguments[0].ToDisplayString();
        return $"return this.SecretService.Result<{returnType}>().{call}";
    }


}