# 验证记录

记录本仓库实际执行过的验证，区分本地通过、云端已通过和尚未执行的检查。对应版本：`0.1.0-preview.1`，目标 Core 依赖 `0.1.5`。最后更新：2026-12-31，仓库首次推送前。

## 当前结论

| 范围 | 状态 | 实际结果 |
| --- | --- | --- |
| 本地官方构建（默认目标） | 通过 | 0 warning / 0 error；36 tests 全部通过 |
| 本地覆盖率 | 通过 | 产品代码行 79 / 79 = 100%；分支 20 / 20 = 100% |
| GitHub Actions 真实构建/测试 | 待验证 | 本地成果已存在，首次推送后核对 |
| SonarCloud 真实分析与质量门禁 | 待验证 | 首次推送后核对；本地无令牌时 Sonar 阶段跳过 |
| 本地模拟打包与包内容 | 通过 | 生成 `0.1.0-preview.1` 的 `.nupkg` 与 `.snupkg`，已核对结构与依赖；不代替真实 CI 打包 |
| 真实 NuGet 发布 | 未执行 | 预览阶段不向外部源推送 |

本表会在真实远程结果产生后更新，不能用本地结果代替云端证据。

## 本地环境与命令

- Windows 工作区，项目引用模式：本仓库引用同级 `Scorpio.Core` 源码（`v0.1.5` 对应源码）。.NET SDK `10.0.100`；构建工具固定为仓库 `.config/dotnet-tools.json` 中的版本。
- 官方入口：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

- 实际执行 Clean → Build（Debug）→ Test → GenerateReports，退出码 0。编译与测试两段均为 0 warning / 0 error；`dotnet test` 报告 36 passed、0 failed、0 skipped。
- 本地未配置 Sonar 令牌时，Sonar 阶段给出跳过告警并回退到本地 Build/Test；Package、Publish 条件不满足而跳过。这是本地流程，不是 CI 或 Sonar 已经通过的证据。

## 本地覆盖率

`Test` 通过 XPlat Code Coverage（OpenCover 格式）收集，ReportGenerator 生成 `.coverreports/index.html`。以下为读取最新 OpenCover XML 后对 `[Scorpio.ObjectMapping]` 产品类型序列点的汇总：

| 产品类型/文件 | 已覆盖 / 有效行 | 覆盖率 |
| --- | ---: | ---: |
| `DefaultObjectMapper` | 49 / 49 | 100% |
| `DefaultObjectMapper<T>` | 4 / 4 | 100% |
| `NotImplementedAutoObjectMappingProvider` | 2 / 2 | 100% |
| `ObjectMapperExtensions` | 12 / 12 | 100% |
| `ObjectMappingConventionalRegistrar` | 5 / 5 | 100% |
| `ObjectMappingModule` | 6 / 6 | 100% |
| `ObjectMappingServiceSelector` | 1 / 1 | 100% |
| **合计** | **79 / 79** | **100%** |

覆盖率配置只收集 `[Scorpio.ObjectMapping]*`，并排除测试程序集、生成的代码与编译器生成成员；`Scorpio.Core` 源码不计入本仓库分子或分母。100% 指上述可测序列点，不等同于对所有输入组合、第三方映射器或性能的证明。

最新 OpenCover 汇总（Release，最后一次模拟打包验证）：7 / 7 个类型、16 / 16 个方法有点命中；79 / 79 个序列点与 20 / 20 个分支点均命中。

## 测试验证范围

36 项测试使用真实的 `Microsoft.Extensions.DependencyInjection.ServiceCollection`（部分辅助路径使用轻量 `IServiceProvider`）和真实模块注册，覆盖：

- `ObjectMappingModule` 的默认瞬态/单例生命周期、上下文提供程序隔离、具体专用映射器的约定注册、默认占位提供程序的异常。
- `DefaultObjectMapper` 新建与已有目标：专用映射器优先、源 `IMapTo<TDestination>` 优先于目标 `IMapFrom<TSource>`、更新时保留并返回同一目标实例、专用映射器通过独立作用域解析。
- 源对象为空时新建/更新均返回 `default`，不调用映射器或提供程序；源对象非空但属性为空的路径继续映射。
- `IMapFrom<TSource>` 的公共单参数构造函数（精确源类型、源接口/基类、派生源）、多构造函数回退 `MapFrom`、无可用构造函数回退自动提供程序、约定内部异常被吞掉并回退且不记录日志。
- 替换非泛型与上下文自动映射提供程序、异常传播、已有目标提供程序更新路径。测试提供程序的行为用于证明这些分派规则，不代表库内置属性映射。
- `ObjectMapperExtensions` 的新建/更新运行时类型调用、不兼容类型与映射内部异常经反射包装的边界。

测试不包含性能基准、第三方容器/动态代理集成或真实 AutoMapper/Mapster 互操作测试。核心设计边界见 [README](../README.md)。

## 本地模拟打包

仅设置模拟 CI/tag 环境变量，目标为 `Package`（不执行 Publish、不向任何外部源推送），其余构建与覆盖率收集照常执行：

```powershell
$env:GITHUB_ACTIONS = 'true'
$env:GITHUB_EVENT_NAME = 'push'
$env:GITHUB_REF = 'refs/tags/v0.1.0-preview.1'
$env:GITHUB_RUN_NUMBER = '42'
$env:GITHUB_SHA = '0000000000000000000000000000000000000000'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 --target=Package --openCoverage=false
```

退出码 0；Release 两个项目的编译结果均 0 warning / 0 error；36 tests 通过。生成 `artifacts/Scorpio.ObjectMapping.0.1.0-preview.1.nupkg`（19,396 字节）与 `Scorpio.ObjectMapping.0.1.0-preview.1.snupkg`（16,797 字节）。用 `ZipArchive` 检查内容与 `.nuspec`：

- 普通包包含 `lib/net10.0/Scorpio.ObjectMapping.dll`、对应 XML 文档，以及 `lib/netstandard2.0/Scorpio.ObjectMapping.dll`、对应 XML 文档；包含 `README.md`。
- `.nuspec` 的 id 为 `Scorpio.ObjectMapping`，版本 `0.1.0-preview.1`；`net10.0` 与 `.NETStandard2.0` 两个依赖组均引用 `Scorpio` `0.1.5`。
- 符号包包含上述两个目标框架的 `Scorpio.ObjectMapping.pdb`，普通包不带 PDB。

这是首次 git 提交之前的本地模拟结果；发布包元数据中的源码提交等信息须以之后真实 CI 产物为准。

## 待推送后补充

首次推送后会在此记录：真实 GitHub Actions 运行链接与提交、Release 编译警告/测试/覆盖率 artifact、SonarCloud 项目主分支与质量门禁、Sonar 新发现问题（若有）及修复提交。
