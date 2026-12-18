#region LICENSE

// Copyright 2025 wjybxx(845740757@qq.com)
// 
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// 
//     http://www.apache.org/licenses/LICENSE-2.0
// 
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

#endregion

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Wjybxx.Commons;
using Wjybxx.Commons.Collections;
using Wjybxx.Commons.Concurrent;
using Wjybxx.Commons.Inject;

namespace Wjybxx.BigCat.Fx
{
/// <summary>
/// 框架工具类(允许unity项目扩展)
/// </summary>
public static class FxUtils
{
    /// <summary>
    /// 当前线程运行的Worker，Node也会发布到这里
    /// </summary>
    public static readonly ThreadLocal<IWorker> CURRENT_WORKER = new();

    /// <summary>
    /// 当前运行中的所有Node -- 用于未来支持单进程下启动多个服务器。
    /// 
    /// 经过反复地思考权衡，允许一个进程内启动多个Node是简单可靠的方式，代价是增加一部分开销 -- 不会太多。
    /// 如果在一个Node内启动多个服务器，虽然资源利用率更高，但编程复杂，尤其对Rpc客户端不友好。
    /// 如果需要查询当前线程的Node，可通过Worker查询。
    ///
    /// C#居然连CopyOnWrite集合都没有...
    /// </summary>
    public static readonly ConcurrentDictionary<INode, bool> CURRENT_NODES = new();
    /// <summary>
    /// Rpc对象池大小
    ///
    /// TODO 抽取全局框架配置类
    /// </summary>
    public static readonly int RPC_POOL_SIZE = EnvironmentUtil.GetIntVar("Wjybxx.BigCat.Fx.RpcPoolSize", 1024);

    /** worker发到node的rpc请求 - 发送，包含request，promise,rid */
    public const int TYPE_WORKER_NODE_REQUEST = 1;
    /** worker发到node的rpc响应 - 发送，包含Response */
    public const int TYPE_WORKER_NODE_RESPONSE = 2;

    /** 收到网络层的Request - 接收 */
    public const int TYPE_NET_NODE_REQUEST = 3;
    /** 收到网络层的Response - 接收 */
    public const int TYPE_NET_NODE_RESPONSE = 4;

    /** node发到worker的rpc请求 - 派发请求，包含request */
    public const int TYPE_NODE_WORKER_REQUEST = 5;
    /** node发到worker的rpc结果 - 设置Promise，包含Response */
    public const int TYPE_NODE_WORKER_RESPONSE = 6;

    /** 创建所有的模块 */
    public static void CreateModules(WorkerBuilder builder) {
        List<EventLoopModule> moduleList = new(builder.ModuleClasses.Count);
        if (builder.Delegated.ModuleList.Count > 0) {
            moduleList.AddRange(builder.Delegated.ModuleList);
        }
        IInjector injector = builder.Injector;
        foreach (Type moduleClass in builder.ModuleClasses) {
            EventLoopModule workerModule = (EventLoopModule)injector.GetInstance(moduleClass);
            if (CollectionUtil.ContainsRef(moduleList, workerModule)) {
                throw new ArgumentException("Duplicate Module: " + moduleClass);
            }
            moduleList.Add(workerModule);
        }
        foreach (EventLoopModule module in moduleList) {
            builder.Delegated.AddModule(module);
        }
    }

    /// <summary>
    /// 导出服务到注册表
    /// </summary>
    public static void ExportService(WorkerBuilder builder) {
        // 没有服务时不要求绑定Rpc注册表（纯客户端）
        if (builder.ServiceClasses.Count == 0) {
            return;
        }
        IInjector injector = builder.Injector;
        IRpcMethodRegistry registry = injector.GetInstance<IRpcMethodRegistry>();
        foreach (Type clazz in builder.ServiceClasses) {
            object instance = injector.GetInstance(clazz);
            ExportService(registry, clazz, instance);
        }
    }

    /** 导出Rpc服务 */
    public static void ExportService(IRpcMethodRegistry registry, Type serviceInterface, object serviceImpl) {
        if (!serviceInterface.IsInstanceOfType(serviceImpl)) {
            throw new ArgumentException($"interface: {serviceInterface}, impl: {serviceImpl.GetType()}");
        }
        // public static void export(RpcMethodRegistry registry, RpcServiceExample instance) {}
        // Exporter默认在同命名空间下
        Type exporter = serviceInterface.Assembly.GetType(serviceInterface.FullName + "Proxy", false);
        if (exporter == null) {
            throw new ArgumentException("Exporter is absent, service: " + serviceInterface.FullName);
        }
        MethodInfo? methodInfo = exporter.GetMethod("Export", BindingFlags.Public | BindingFlags.Static);
        if (methodInfo == null) {
            throw new ArgumentException($"Export method is absent, type: {exporter.FullName}, service: {serviceInterface.FullName}");
        }
        try {
            methodInfo.Invoke(null, new[] { registry, serviceImpl });
        }
        catch (Exception e) {
            throw new Exception("service:" + serviceInterface, e);
        }
    }

    /** 导出Rpc方法信息 */
    public static void ExportMethodInfo(NodeBuilder builder) {
        // 按程序集分组，避免对同一程序集重复扫描
        IRpcMethodRegistry registry = builder.Injector.GetInstance<IRpcMethodRegistry>();
        foreach (var grouping in builder.RpcPackages.GroupBy(type => type.Assembly, type => type.Namespace)) {
            HashSet<string> namespaces = grouping.ToHashSet();
            foreach (var type in grouping.Key.ExportedTypes) { // 只访问公开类型
                if (!namespaces.Contains(type.Namespace)) {
                    continue;
                }
                if (!type.IsDefined(typeof(RpcServiceAttribute))) {
                    continue;
                }
                ExportMethodInfo(registry, type);
            }
        }
    }

    public static void ExportMethodInfo(IRpcMethodRegistry registry, Type serviceInterface) {
        RpcServiceAttribute serviceAnno = serviceInterface.GetCustomAttribute<RpcServiceAttribute>();
        if (serviceAnno == null) {
            throw new ArgumentException("target is not RpcService: " + serviceInterface);
        }
        foreach (MethodInfo method in CollectRpcMethods(serviceInterface)) {
            RpcMethodAttribute methodAnno = method.GetCustomAttribute<RpcMethodAttribute>();
            if (methodAnno == null) {
                continue;
            }
            // 获取RpcContext的类型和方法参数类型
            Type? ctxType;
            Type? pType;
            ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Length > 0 && IsRpcContextType(parameters[0].ParameterType)) {
                ctxType = parameters[0].ParameterType;
                pType = parameters.Length > 1 ? parameters[1].ParameterType : null;
                if (ctxType.IsByRef) { // ref RpcContext
                    ctxType = ctxType.GetElementType();
                }
                if (parameters.Length > 2) {
                    throw new ArgumentException(FormatMethod(serviceInterface, method)
                                                + ": rpc method supports at most one parameter besides RpcContext");
                }
            } else {
                ctxType = null;
                pType = parameters.Length > 0 ? parameters[0].ParameterType : null;
                if (parameters.Length > 1) {
                    throw new ArgumentException(FormatMethod(serviceInterface, method)
                                                + ": rpc method supports at most one parameter");
                }
            }
            // 参数可能声明为in/ref/out，需要剥离ByRef才能用于序列化
            if (pType != null && pType.IsByRef) {
                pType = pType.GetElementType();
            }
            // 返回值类型可能在Future和RpcContext的泛型参数中
            Type? rType;
            if (ctxType != null) {
                rType = ctxType.GenericTypeArguments[0]; // TypeArguments是类型实参
            } else {
                rType = method.ReturnType;
                if (IsFutureType(rType)) { // 声明类型可能是无泛型的Future
                    rType = rType.IsGenericType ? rType.GenericTypeArguments[0] : null;
                }
            }
            rType = VoidToObject(rType);
            RpcMethodInfo methodInfo = new RpcMethodInfo(
                serviceInterface.Name, method.Name,
                serviceAnno.ServiceId, methodAnno.MethodId,
                pType, rType);
            registry.Register(methodInfo);
        }
    }

    /// <summary>
    /// 收集服务上的所有候选方法。
    ///
    /// 注：
    /// 1.接口类型的<see cref="Type.GetMethods()"/>不返回父接口的方法（与class语义不同），因此需要显式合并父接口；
    /// 2.class服务也需要合并接口方法：接口成员上声明的<see cref="RpcMethodAttribute"/>不会被子类实现继承，
    ///   不合并则接口声明的RPC方法（如<see cref="IExtensibleService.Execute"/>）将缺少methodInfo；
    /// </summary>
    private static List<MethodInfo> CollectRpcMethods(Type serviceType) {
        HashSet<MethodInfo> result = new HashSet<MethodInfo>(serviceType.GetMethods());
        foreach (Type parent in serviceType.GetInterfaces()) {
            result.AddAll(parent.GetMethods());
        }
        return result.ToList();
    }

    private static string FormatMethod(Type serviceInterface, MethodInfo method) {
        return serviceInterface.FullName + "." + method.Name;
    }

    private static Type? VoidToObject(Type? clazz) {
        if (clazz == null || clazz == typeof(VoidClass) || clazz == typeof(void)) {
            return typeof(object);
        }
        return clazz;
    }

    private static bool IsRpcContextType(Type type) {
        if (type.IsByRef) { // ref RpcContext
            type = type.GetElementType()!;
        }
        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(RpcContext<>);
    }

    /// <summary>
    /// 测试类型是否是Future类型
    /// 注：RPC返回值只能使用常见的Future类型。
    /// </summary>
    private static bool IsFutureType(Type type) {
        if (!type.IsGenericType) {
            return type == typeof(Task) || type == typeof(ValueTask)
                                        || type == typeof(ValueFuture) || type == typeof(IFuture);
        }
        Type genericDefine = type.GetGenericTypeDefinition();
        return genericDefine == typeof(Task<>) || type == typeof(ValueTask<>)
                                               || genericDefine == typeof(ValueFuture<>)
                                               || genericDefine == typeof(IFuture<>);
    }
}
}