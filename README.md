# Scorpio.ObjectMapping

[![CI](https://github.com/project-scorpio/Scorpio.ObjectMapping/actions/workflows/ci.yml/badge.svg)](https://github.com/project-scorpio/Scorpio.ObjectMapping/actions/workflows/ci.yml)

Scorpio 的对象映射约定与分派组件：按类型选择专用映射器，支持 `IMapTo<T>` / `IMapFrom<T>` 约定，并把无法按约定处理的对象交给可替换的自动映射提供程序。

当前是独立新仓库的 **预览版 `0.1.0-preview.1`**，尚未发布到公共 NuGet 源。它面向 [Scorpio.Core](https://github.com/project-scorpio/Scorpio.Core) `0.1.5`；本仓库的版本号与对 Core 的依赖版本彼此独立。

> 本库不是完整的属性复制引擎。默认没有配置任何自动映射实现；需要属性映射时，请实现 `IAutoObjectMappingProvider`（或泛型版本）并接入你选择的映射器。

## 包与依赖

| 包 | 目标框架 | 内容 |
| --- | --- | --- |
| `Scorpio.ObjectMapping` | `netstandard2.0;net10.0` | `IObjectMapper`、`IObjectMapper<TContext>`、专用映射器契约、`IMapTo<T>` / `IMapFrom<T>`、自动映射提供程序契约、`ObjectMappingModule` 与运行时类型扩展方法 |

工作区同时包含同级 `Scorpio.Core` 源码时，本地构建默认走项目引用；独立 checkout 与 CI 使用固定版本 `Scorpio` `0.1.5` 的源码构建。当前公开 `nuget.org` 上尚未发布 `Scorpio` `0.1.5`，所以 CI 会检出同级 Core 的 `v0.1.5` 源码来验证兼容性。构建、版本与发布细节见 [构建、版本与发布](docs/build-and-release.md)，实际验证范围见 [验证记录](docs/verification.md)。

## 在 Scorpio 模块宿主中使用

在模块上声明依赖 `ObjectMappingModule`：

```csharp
using Scorpio.Modularity;
using Scorpio.ObjectMapping;

[DependsOn(typeof(ObjectMappingModule))]
public sealed class AppModule : ScorpioModule
{
}
```

`ObjectMappingModule` 会：

- 添加默认的 `IObjectMapper` → `DefaultObjectMapper`（瞬态）与 `IAutoObjectMappingProvider` → 抛 `NotImplementedException` 的默认提供程序（单例）。
- 添加泛型上下文的 `IObjectMapper<TContext>` → `DefaultObjectMapper<TContext>`（瞬态）与 `IAutoObjectMappingProvider<TContext>` → 对应默认提供程序（单例）。
- 通过约定扫描所在测试/模块程序集中的具体类，自动注册其实现的 `IObjectMapper<TSource, TDestination>`。

解出映射器后即可调用：

```csharp
using Microsoft.Extensions.DependencyInjection;
using Scorpio.ObjectMapping;

var mapper = provider.GetRequiredService<IObjectMapper>();
OrderDto dto = mapper.Map<OrderSource, OrderDto>(source);
```

## 1. 为类型对注册专用映射器

实现 `IObjectMapper<in TSource, TDestination>`，由约定注册自动发现，无需手工加 `AddTransient`：

```csharp
using Scorpio.ObjectMapping;

public sealed class OrderSource
{
    public string Code { get; set; } = string.Empty;
    public string Customer { get; set; } = string.Empty;
}

public sealed class OrderDto
{
    public string Code { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
}

public sealed class OrderMapper : IObjectMapper<OrderSource, OrderDto>
{
    public OrderDto Map(OrderSource source) => new()
    {
        Code = source.Code,
        CustomerName = source.Customer,
    };

    public OrderDto Map(OrderSource source, OrderDto destination)
    {
        destination.Code = source.Code;
        destination.CustomerName = source.Customer;
        return destination;
    }
}
```

`Map(source)` 创建目标对象；`Map(source, destination)` 更新并返回传入的同一个目标实例。使用 `DefaultObjectMapper` 时，专用映射器在独立作用域中解析，因此可以依赖作用域服务。

## 2. 源对象约定：`IMapTo<TDestination>`

源类型实现 `IMapTo<TDestination>` 后，即使没有专用映射器也能按约定映射：

```csharp
using Scorpio.ObjectMapping;

public sealed class CustomerSource : IMapTo<CustomerDto>
{
    public string Name { get; set; } = string.Empty;

    public CustomerDto MapTo() => new() { DisplayName = Name };

    public void MapTo(CustomerDto destination) => destination.DisplayName = Name;
}

public sealed class CustomerDto
{
    public string DisplayName { get; set; } = string.Empty;
}
```

## 3. 目标对象约定：`IMapFrom<TSource>`

目标类型实现 `IMapFrom<TSource>` 后，默认映射器可调用其构造函数或 `MapFrom`：

```csharp
using Scorpio.ObjectMapping;

public sealed class CustomerProfile : IMapFrom<CustomerSource>
{
    public string DisplayName { get; set; } = string.Empty;

    public void MapFrom(CustomerSource source) => DisplayName = source.Name;
}
```

新建目标（`Map<TSource, TDestination>(source)`）时，检查目标类型的**公共单参数构造函数**：

- 恰有一个构造函数的参数可接受 `TSource`：由 `Activator.CreateInstance(destinationType, source)` 创建，不再调用 `MapFrom`。
- 没有或有多个这样的构造函数：尝试无参构造，再调用 `IMapFrom<TSource>.MapFrom(source)`。
- 约定创建或 `MapFrom` 抛异常（包括缺少可用构造函数）时，异常会被吞掉并回退到自动映射提供程序。不会记录日志，也不会保留内部异常。

更新已有目标（`Map(source, destination)`）时直接调用目标对象的 `MapFrom(source)` 并返回原目标，不检查构造函数。此路径的异常不会被吞掉。

## 4. 分派顺序与语义

`DefaultObjectMapper` 的新建路径按以下顺序处理；每一步命中后即返回：

1. `source is null`：直接返回 `default`，不解析映射器，也不调用提供程序。
2. 从新作用域解析 `IObjectMapper<TSource, TDestination>`；存在则调用其 `Map(source)`。
3. `source` 实现 `IMapTo<TDestination>`：调用 `MapTo()`，不会再调用目标类型的 `MapFrom`。
4. `TDestination` 实现 `IMapFrom<TSource>`：按上一节的构造函数规则创建或初始化。
5. 将源对象交给 `AutoObjectMappingProvider.Map<TSource, TDestination>(source)`。

已有目标的路径：

1. `source is null`：直接返回 `default`，不调用专用映射器或提供程序。
2. 专用 `IObjectMapper<TSource, TDestination>` 存在则调用 `Map(source, destination)`。
3. 否则若 `source` 实现 `IMapTo<TDestination>`：调用 `MapTo(destination)` 并返回传入的目标。
4. 否则若 `destination` 实现 `IMapFrom<TSource>`：调用 `MapFrom(source)` 并返回传入的目标。
5. 否则调用 `AutoObjectMappingProvider.Map(source, destination)`。

源端的 `IMapTo<TDestination>` 优先于目标端的 `IMapFrom<TSource>`；专用映射器优先于二者；二者都优先于自动映射提供程序。除步骤 1 外，上述分派顺序均为同步调用。

## 5. 接入自动映射提供程序

库自带实现的 `IAutoObjectMappingProvider` 和 `IAutoObjectMappingProvider<TContext>` **仅用于占位**：任何到达自动映射步骤的调用都会抛 `NotImplementedException`，消息会指出请求的源/目标类型。请用应用自己的实现替换它，例如把调用委托给 AutoMapper、Mapster 或手写映射表：

```csharp
using Microsoft.Extensions.DependencyInjection;
using Scorpio.Modularity;
using Scorpio.ObjectMapping;

[DependsOn(typeof(ObjectMappingModule))]
public sealed class AppModule : ScorpioModule
{
    public override void ConfigureServices(ConfigureServicesContext context)
    {
        // 用于非泛型 IObjectMapper；后注册的单例会被 GetRequiredService<IAutoObjectMappingProvider>() 选用。
        context.Services.AddSingleton<IAutoObjectMappingProvider, MyAutoMappingProvider>();

        // 使用 IObjectMapper<OrdersContext> 时，替换该上下文的提供程序。
        context.Services.AddSingleton<IAutoObjectMappingProvider<OrdersContext>, MyOrdersAutoMappingProvider>();
    }
}
```

`MyAutoMappingProvider` 需实现两个重载：`Map<TSource, TDestination>(object source)` 与 `Map<TSource, TDestination>(TSource source, TDestination destination)`。`DefaultObjectMapper<TContext>` 只使用注入给它的 `IAutoObjectMappingProvider<TContext>`，不会回退到非泛型提供程序。提供程序抛出的异常会向调用方传播。

## 6. 运行时类型重载

当源/目标类型只在运行时已知时，可用 `ObjectMapperExtensions.Map`：

```csharp
object created = mapper.Map(typeof(OrderSource), typeof(OrderDto), source);
object updated = mapper.Map(typeof(OrderSource), typeof(OrderDto), source, existingDto);
```

扩展方法通过反射调用 `IObjectMapper` 上的泛型方法，并返回 `object`。调用方要保证传入的运行时类型与对象兼容；被调用映射代码的异常会由反射包装为 `System.Reflection.TargetInvocationException`。

## 7. 上下文映射器

`IObjectMapper<TContext>` 是自带独立提供程序的命名上下文接口，便于同一应用隔离多套映射配置。`ObjectMappingModule` 已注册泛型上下文映射器及默认占位提供程序。替换 `IAutoObjectMappingProvider<TContext>` 后即可让 `DefaultObjectMapper<TContext>` 使用该上下文的映射规则。非泛型 `IObjectMapper` 与 `IObjectMapper<TContext>` 是不同服务；需要哪一个就注入/解析哪一个。

## 迁移与边界

- 本仓库从旧 `scorpio` 单体的 `Scorpio.ObjectMapping` 模块迁移而来，保留 `IObjectMapper`、约定映射接口、默认分派顺序与运行时类型扩展的熟悉用法；旧单体与 Core 不变。
- 保留旧 `NotImplementedAutoObjectMappingProvider` 的占位与异常语义，并修正了已有目标自动映射异常消息中的 `Can not map from ... to ...` 文案。该实现是内部类型，请经 `IAutoObjectMappingProvider` 或对应泛型接口解析和使用，不要直接构造。
- 本库不内置 AutoMapper、Mapster、表达式树、反射属性复制、集合批量映射或 DI 扫描以外的映射注册器。没有自动提供程序时，只有专用映射器、`IMapTo<TDestination>` 或 `IMapFrom<TSource>` 的成功路径能产出结果。
- 仅捕获/回退“新建路径中目标 `IMapFrom` 约定”的异常；它也会掩盖构造函数或 `MapFrom` 内的真实错误。需要暴露或记录这些错误时，请改用专用映射器或显式调用目标构造函数。
- 测试直接使用真实的 `ServiceCollection` 与 `ObjectMappingModule`，另用记录型提供程序验证分派和异常边界；不包含性能基准或第三方映射器集成测试。

## 本地验证

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 --openCoverage=false
```

当前本地结果：官方构建 0 warning / 0 error，**36 tests 全部通过**，产品代码行覆盖 **79 / 79 = 100%**（OpenCover 序列点）。详见 [验证记录](docs/verification.md)。
