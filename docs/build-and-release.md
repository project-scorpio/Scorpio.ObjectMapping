# 构建、版本与发布

本文说明独立 `Scorpio.ObjectMapping` 仓库的本地构建、覆盖率、版本号与 GitHub Actions 流程。当前是预览阶段，版本为 **`0.1.0-preview.1`**，尚未发布到公共 NuGet 源。实际已经执行的验证和未执行项见[验证记录](verification.md)。

## 入口与参数

需要可执行的 Windows PowerShell 5.1 / PowerShell 7 或 Bash。`build.ps1` 默认要求 .NET SDK `10.0.100`，也读取 `build.config` 中的 `DOTNET_VERSION=10.0.100` 作为最低版本：系统已满足时沿用系统 SDK；缺失或过旧时才在工作区 `.dotnet/` 安装并临时加入 `PATH`，不会修改系统级 SDK。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 --openCoverage=false
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 --target=Build --configuration=Release
```

```bash
./build.sh --openCoverage=false
```

`build.cmd` 是 `build.ps1` 的 Windows 包装并转发参数。入口先执行 `dotnet tool restore`、`dotnet-cake --bootstrap` 和 `build.cake`。工具固定在 `.config/dotnet-tools.json`：Cake `6.2.0`、ReportGenerator `5.5.11`、SonarScanner `12.2.0`。Cake 参数为 `--target=...`、`--configuration=...`；本地默认 `Debug`，CI 为 `Release`。

| 目标 | 本地 | GitHub Actions | 作用 |
| --- | --- | --- | --- |
| `Clean` | 运行 | 运行 | 清理源码/测试的 `bin`、`obj`，以及 `artifacts/`、`TestResults/`、`.coverreports/` |
| `Build` | 运行 | 由 Sonar 阶段调用 | 按项目构建源码与测试，避免跨目录项目引用配置丢失 |
| `Test` | 运行 | 由 Sonar 阶段调用 | 跑 `net10.0` 测试，收集 OpenCover 并生成 HTML 覆盖报告 |
| `Sonar` | 跳过 | 运行 | 有令牌时 begin → Build/Test → end；无令牌时记录警告并回退 Build/Test |
| `Package` | 跳过 | 仅 `dev`（非 PR）或 `v*` tag | 生成 `.nupkg` / `.snupkg` |
| `Publish` | 跳过 | 仅 `dev`（非 PR）或 `v*` tag | 推送包到配置的 NuGet 源 |
| `Default` | Clean → Build → Test → ReportGenerator | Sonar（及按条件打包发布） | 默认入口 |

本地默认目标不运行 Sonar、打包或发布，因为条件不满足而跳过依赖不算失败；显式 `--target=Package` 等在不满足条件时可能报 `Could not reach target ... skipped due to a criteria`，这是预期行为。本地自动化请传 `--openCoverage=false`，否则默认目标会尝试打开 HTML 报告。

### 按项目构建

仓库有意不提交 `.sln`。`build.cake` 直接遍历 `_context.SourceProjects` / `TestProjects` 并逐项目构建：作为项目引用的同级 `Scorpio.Core` 位于仓库之外，逐项目调用能正确继承 `Release`。`Test` 通过 `_context.TestProjects` 而不是解决方案发现测试工程。

### 测试与覆盖率

`Test` 使用 `coverlet.runsettings`，以 XPlat Code Coverage 的 OpenCover 格式写入 `TestResults/**/coverage.opencover.xml`。配置只收集 `[Scorpio.ObjectMapping]*` 并排除测试、生成代码/编译器生成成员，避免把同级 `Scorpio.Core` 的源码算入本仓库。

`GenerateReports` 要求至少有一份覆盖率文件，并让 ReportGenerator 使用 `-assemblyfilters:+Scorpio.ObjectMapping`，HTML 报告 `.coverreports/index.html` 只显示本仓库程序集。测试失败、无覆盖率或 ReportGenerator 失败都会让构建失败。

### SonarCloud

`Sonar` 阶段只读取环境变量 `SONAR_TOKEN`，不会放入命令行或日志。项目键为 `project-scorpio_Scorpio.ObjectMapping`，组织为 `project-scorpio`，服务为 `https://sonarcloud.io`，报告路径为 `TestResults/**/coverage.opencover.xml`。

- `sonar.exclusions` 排除 `bin`、`obj`、`artifacts`、`TestResults`、`.coverreports`、`.dotnet`、`tools`，以及从同级目录编译进来的 `**/Scorpio.Core/**`。
- `sonar.coverage.exclusions` 只排除 `build.ps1`、`build.sh`、`build.cmd` 这类没有 .NET 覆盖率语义的 CI 脚本，不排除产品源码。
- PR 传入 `sonar.pullrequest.key`，在 GitHub Actions 还显式提供 `branch` / `base`；非 PR 且分支名不是 `main` 时附加 `sonar.branch.name`，推到 `main` 的分析不附加分支名，作为项目主分支分析。

没有令牌时 Sonar 步骤告警并回退 Build/Test，本地构建因此仍可成功；真实 Cloud 结果需在远程 push 后确认。云端是否已执行及门禁结论只以[验证记录](verification.md)中实际核对的结果为准，不能用本地构建代替。

## 依赖模式

根 `Directory.Build.props` 根据是否存在同级 Core 源项目自动选择：

- **本地项目模式（完整工作区默认）**：`Scorpio.ObjectMapping` 通过 `ProjectReference` 引用 `../Scorpio.Core/src/Scorpio/Scorpio.csproj`；改 Core 或本库源码后直接重建即可。
- **NuGet 包模式（独立 checkout / 显式覆盖）**：通过 `PackageReference` 还原固定版本 `Scorpio 0.1.5`。可传 `-p:UseLocalProjectReferences=false` 强制包模式，或 `-p:UseLocalProjectReferences=true` 强制源码模式。

当前 `nuget.org` 公开的 `Scorpio` 最新仍不是 `0.1.5`。完整本地工作区可用已有本地 feed 验证包模式；真实 CI 由 workflow 检出公开的 `Scorpio.Core` `v0.1.5` tag 到同级目录，使用源码模式验证对应该 tag 的兼容性，不依赖未发布的 Core 包。以后升级 Core 时必须同步更新 workflow 检出 tag、`versions.props` 的 `ScorpioNuGetVersion` 和本库按需调整的代码。

## 独立版本号

`versions.props` 是唯一版本来源：当前 `ScorpioObjectMappingVersionPrefix=0.1.0`、`Suffix=preview.1`，所以预览包版本为 `0.1.0-preview.1`；`AssemblyVersion=0.1.0.0`，`FileVersion=0.1.0.<build>`。`ScorpioNuGetVersion=0.1.5` 是独立的 Core 依赖版本，不随本库版本或每日后缀变化。

| 场景 | 版本规则 |
| --- | --- |
| 本地默认 | 使用已提交后缀和 `VersionBuild`（0）；构建只校验，不生成发布包 |
| tag `v*` | tag 触发发布时保留已提交 `0.1.0-preview.1` |
| `dev` 非 PR，例如 build 103 | 在后缀后追加 `-dev.103`，即 `0.1.0-preview.1-dev.103` |
| 清空 `Suffix` | 可用于正式版 `0.1.0`，仍需维护者评审发布 |

`Cake` 的 `Build`/`Package` 把计算出的 `ScorpioObjectMappingVersionSuffix` 和 `ScorpioObjectMappingVersionBuild` 传给 MSBuild。`.csproj` 的 `VersionPrefix`、`VersionSuffix`、`AssemblyVersion`、`FileVersion` 均引用这些属性，不需要逐项改版本。

## GitHub Actions

`.github/workflows/ci.yml` 在 `push` 到 `main`、`dev`、`v*` tag、面向 `main`/`dev` 的 `pull_request` 以及 `workflow_dispatch` 时运行。job 在 `windows-latest` 上运行（超时 45 分钟，`permissions: contents: read`），步骤为：

1. `actions/checkout@v7`，完整历史（`fetch-depth: 0`）。
2. `actions/setup-dotnet@v6` 安装 .NET SDK `10.0.100`。
3. 若同级 `Scorpio.Core` 缺失，浅克隆公开的 `project-scorpio/Scorpio.Core` `v0.1.5` tag；克隆失败则 job 失败。
4. 运行 `./build.ps1`（Release），环境提供 `SONAR_TOKEN`、`NUGET_API_KEY`、`NUGET_SOURCE`、`NUGET_SYMBOL_SOURCE` 的 secrets 映射。
5. 无论成功或失败，尝试用 `actions/upload-artifact@v7` 上传 `TestResults/**`、`.coverreports/**` 与可选 `artifacts/*.nupkg`、`*.snupkg`；artifact 名称带 `run_number`/`run_attempt`，保留 14 天。

| 触发 | 行为 |
| --- | --- |
| PR 到 `main`/`dev` | Release、Sonar 或回退 Build/Test；不打包、不发布，并发时取消旧运行 |
| 推送到 `main` | Release、Sonar 或回退；不打包、不发布 |
| 推送 `dev` 或 `v*` tag，或对应分支手动触发 | Release、Sonar 或回退 → Package → Publish；缺少发布凭据时 Publish 失败 |
| 其他分支推送 | Release、Build/Test 与 Sonar（若可用），不发布 |

本仓库为新建仓库，只配置 GitHub Actions，不使用 AppVeyor。workflow 只有只读内容权限；PR 的并发运行会自动取消旧运行。

### Secrets

在组织或仓库的 Actions secrets 配置，不提交到仓库：

| 名称 | 说明 |
| --- | --- |
| `NUGET_API_KEY`（兼容 `NugetApiKey`） | 发布必需；`dotnet nuget push --api-key` 使用 `AppendQuotedSecret` 掩码 |
| `NUGET_SOURCE`（兼容 `NugetPushUrl`） | 发布目标源；都不设置时默认 `https://www.myget.org/F/project-scorpio/api/v2/package` |
| `NUGET_SYMBOL_SOURCE`（兼容 `SymbolsPushUrl`） | 符号包源；未设置沿用 `NUGET_SOURCE` |
| `SONAR_TOKEN` | 可由组织级 secrets 提供；未设置时本地 Sonar 阶段跳过并回退构建测试 |

普通包先于 `.snupkg` 推送，带 `--skip-duplicate`；真实外部 NuGet 推送本次迁移未执行，不能由本地模拟推断已具有发布权限。

## 发布前检查

1. 确认 `versions.props` 的本库版本与 `ScorpioNuGetVersion`、workflow 中 Core 检出 tag 一致，相关 Core tag 可访问。
2. 本地运行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 --openCoverage=false`，确认全部测试通过、0 warning / 0 error，HTML 报告只包含 `Scorpio.ObjectMapping`。
3. 确认真实 GitHub Actions 的 `main` 运行成功，覆盖率产物与 Sonar 门禁符合要求；参考[验证记录](verification.md)中的当前事实。
4. 先在 `dev` 验证每日版本与临时源、再在维护者评审后推 tag。创建公共 NuGet 发布、轮换真实密钥与包回滚不属于自动化验证范围。
