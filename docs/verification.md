# 验证记录

记录本仓库实际执行过的验证，区分本地通过、云端已通过和尚未执行的检查。对应版本：`0.1.0-preview.1`，目标 Core 依赖 `0.1.5`。最后更新：2026-12-31，完成真实 CI 与 SonarCloud 核对后。

## 当前结论

| 范围 | 状态 | 实际结果 |
| --- | --- | --- |
| 本地官方构建（默认目标） | 通过 | 0 warning / 0 error；36 tests 全部通过 |
| 本地覆盖率 | 通过 | 产品代码行 79 / 79 = 100%；分支 20 / 20 = 100% |
| GitHub Actions 真实构建/测试 | 通过 | `main` 的 Release 构建、测试、覆盖率报告与 Sonar 分析成功；36 passed，0 failed；CI 覆盖率产物同为 79 / 79 行、20 / 20 分支 |
| SonarCloud 真实分析与质量门禁 | 通过 | `main` 为项目主分支；Quality Gate `OK`，覆盖率 100%，0 bug、0 vulnerability |
| 本地模拟打包与包内容 | 通过 | 生成 `0.1.0-preview.1` 的 `.nupkg` 与 `.snupkg`，已核对结构与依赖；不代替真实 CI 打包 |
| 真实 NuGet 发布 | 未执行 | 预览阶段不向外部源推送 |

最终云端核对的代码提交为 `1ddd862a47e5779cfa98600540b942bde36803b5`，真实运行为 [CI run 52977486410](https://github.com/project-scorpio/Scorpio.ObjectMapping/actions/runs/52977486410)，已成功。该提交删除了最后一份一次性 Sonar 治理工作流并更新本记录；其后的提交只更新文档，不改变产品、测试或构建配置。

## 本地环境与命令

- Windows 工作区，项目引用模式：本仓库引用同级 `Scorpio.Core` 源码（`v0.1.5` 对应源码）。.NET SDK `10.0.100`；构建工具固定为仓库 `.config/dotnet-tools.json` 中的版本。
- 官方入口：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

- 实际执行 Clean → Build（Debug）→ Test → GenerateReports，退出码 0。编译与测试两段均为 0 warning / 0 error；`dotnet test` 报告 36 passed、0 failed、0 skipped。
- 本地未配置 Sonar 令牌时，Sonar 阶段给出跳过告警并回退到本地 Build/Test；Package、Publish 条件不满足而跳过。这是本地流程；云端使用组织的 `SONAR_TOKEN` secret，真实结果见下文。

## 覆盖率

`Test` 通过 XPlat Code Coverage（OpenCover 格式）收集，ReportGenerator 生成 `.coverreports/index.html`。以下为读取 OpenCover XML 后对 `[Scorpio.ObjectMapping]` 产品类型的汇总；本地结果与真实 CI 产物的总计一致：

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

本地最新 OpenCover 汇总：7 / 7 个类型、16 / 16 个方法有点命中；79 / 79 个序列点与 20 / 20 个分支点均命中。

真实 CI 的 [`test-results-2-1` 产物](https://github.com/project-scorpio/Scorpio.ObjectMapping/actions/runs/52975497871/artifacts/18335000434)已下载并独立解析：`DefaultObjectMapper.cs` 53 / 53 行（上表两个类型的合计）、其余文件 26 / 26 行，总计 79 / 79；分支 20 / 20。产物包含 OpenCover XML、HTML 覆盖率报告及明细；测试通过数取自真实 CI 的测试输出。SonarCloud 也独立报告整体覆盖率 100%、行覆盖 100%、分支覆盖 100%、79 条可覆盖行中没有未覆盖行。

覆盖率配置只收集 `[Scorpio.ObjectMapping]*`，并排除测试程序集、生成的代码与编译器生成成员；`Scorpio.Core` 源码不计入本仓库分子或分母。100% 指上述可测序列点，不等同于对所有输入组合、第三方映射器或性能的证明。

## 测试验证范围

36 项测试使用真实的 `Microsoft.Extensions.DependencyInjection.ServiceCollection`（部分辅助路径使用轻量 `IServiceProvider`）和真实模块注册，覆盖：

- `ObjectMappingModule` 的默认瞬态/单例生命周期、上下文提供程序隔离、具体专用映射器的约定注册、默认占位提供程序的异常。
- `DefaultObjectMapper` 新建与已有目标：专用映射器优先、源 `IMapTo<TDestination>` 优先于目标 `IMapFrom<TSource>`、更新时保留并返回同一目标实例、专用映射器通过独立作用域解析。
- 源对象为空时新建/更新均返回 `default`，不调用映射器或提供程序；源对象非空但属性为空的路径继续映射。
- `IMapFrom<TSource>` 的公共单参数构造函数（精确源类型、源接口/基类、派生源）、多构造函数回退 `MapFrom`、无可用构造函数回退自动提供程序、约定内部异常被吞掉并回退且不记录日志。
- 替换非泛型与上下文自动映射提供程序、异常传播、已有目标提供程序更新路径。测试提供程序的行为用于证明这些分派规则，不代表库内置属性映射。
- `ObjectMapperExtensions` 的新建/更新运行时类型调用、不兼容类型与映射内部异常经反射包装的边界。

测试不包含性能基准、第三方容器/动态代理集成或真实 AutoMapper/Mapster 互操作测试。核心设计边界见 [README](../README.md)。

## GitHub Actions 真实验证

- 首次推送 `9cf230bd614da6c89e353b1ade4c55eb9920a410` 的 [CI run 52974699316](https://github.com/project-scorpio/Scorpio.ObjectMapping/actions/runs/52974699316) 已成功，并暴露了两条本仓库的 SonarAnalyzer `S2326` 警告：泛型标记接口上的 `TContext` 被误判为未使用。
- 修复提交 `aab8e6d688ab9a6ed3350a76d9927085978ef4a1` 用 `SuppressMessage` 说明两个上下文类型是依赖注入注册所用的标记，没有删除公共泛型参数或改变 API。其 [CI run 52975497871](https://github.com/project-scorpio/Scorpio.ObjectMapping/actions/runs/52975497871) 在 `Windows / .NET 10` job 中真实完成 Build、Test、SonarScanner 分析及报告上传，整场成功。
- 真实测试结果：36 passed、0 failed、0 skipped。CI 日志中 SonarScanner 的覆盖率统计为 6 个源码文件（即上表七个类型），`ANALYSIS SUCCESSFUL`，并上传了测试结果产物。`main` push 不打预览标签，因此该运行不生成 NuGet 包，也不执行 Publish。
- **警告口径：**本地未启用 Sonar 分析器时 Build/Test 为 0 warning；真实 CI 启用 Sonar 后，日志中的编译警告全部来自固定检出的外部 `Scorpio.Core` `v0.1.5` 源码（如 `ExtensibleOptionsExtensions.cs`、`KeyedServiceActivator.cs`、`StringExtensions.cs`），没有警告指向本仓库的产品源码，也没有 error。修复前的两条 `S2326` 在第二轮已消失，因此不把“本地 0 警告”写成“整个 CI 日志 0 警告”，也不修改依赖仓库来掩盖它。
- 删除最后一份一次性工作流后的 `1ddd862` 运行 [CI run 52977486410](https://github.com/project-scorpio/Scorpio.ObjectMapping/actions/runs/52977486410)，整场成功，Windows / .NET 10 job 的所有步骤均为 success：36 passed、0 failed、0 skipped、0 error，SonarScanner `ANALYSIS SUCCESSFUL`，产物 `test-results-4-1` 已上传；工作流树只剩正常 `ci.yml`。

## SonarCloud 真实分析与门禁

- 服务 `https://sonarcloud.io`，组织 `project-scorpio`，项目键 `project-scorpio_Scorpio.ObjectMapping`，主分支 `main`。清理后的最终提交 `1ddd862` 分析完成后（`analysisDate=2026-12-31T14:02:34+0000`），匿名查询默认质量门禁返回 **`OK`**，全部条件为 OK：新代码可靠性、安全性、可维护性评级均为 1，新代码安全热点审阅 100%；`periods` 为 `mode=days, parameter=30`。不把分支归一前 `aab8e6d` 的短分支结果当作最终结论。
- 项目整体实测（最终 `main`）：覆盖率 **100%**、行覆盖率 **100%**、分支覆盖率 **100%**、79 条可覆盖行、未覆盖行 0、439 行代码；**0 bug、0 vulnerability**。最终新代码窗口 API 返回 `new_lines_to_cover=0`、`new_bugs=0`、`new_vulnerabilities=0`、`new_code_smells=0`；当前窗口没有新增可测行，接口未给出 `new_coverage` / `new_branch_coverage`，因此不把此前短分支报告的新代码覆盖率 100% 当作最终 `main` 的新代码数值。整体覆盖率 100% 是最终主分支真实可核对的数据。可用 [SonarCloud 项目面板](https://sonarcloud.io/dashboard?id=project-scorpio_Scorpio.ObjectMapping)核对。
- 剩余 12 条 code smell（不阻断 Quality Gate）全部属于仓库内的 Windows/Linux 构建脚本，而非 C# 产品代码：`build.ps1` 4 条、`build.sh` 8 条。产品和测试的覆盖率、正确性不受其影响；本阶段不为清除脚本文本规则而重写已跨平台验证的构建入口。
- SonarCloud 首次自动创建项目时把空的主分支记为 `master`，实际分析落在短分支 `main`。已通过仅手动触发的临时治理工作流调用 Sonar API，将短分支数据处理为默认的长期主分支 `main`；该临时工作流在最终仓库中删除，只保留常规 CI，不保存或输出任何令牌。之后由正常 CI 对清理后的 `main` 重新验证。
- 分支归一后还需为新成长生命周期的 `main` 明确新代码口径：通过一次性治理调用 `api/settings/set`，将项目新代码定义设为**最近 30 天**（`sonar.leak.period.type=days`、`sonar.leak.period=30`），随后删除该一次性工作流并由正常 CI 重新分析，才得到上面的最终质量门禁；当前窗口尚无新增可测行，未来的产品改动会按该项目配置进入新代码统计。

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

这是本地模拟结果，不表示包已发布到公共 NuGet；真实外部发布未执行。
