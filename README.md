# 记忆

本地纪念日管理器。生日、纪念日、节日放在同一个日历里，到日子主动提醒你。

Windows 桌面应用，C# + WPF + SQLite。**数据全部留在本机**，不联网、不要账号、没有同步。

当前版本 **v1.0**。

![主界面](docs/main.png)

## 功能

- **日历**：按日 / 按周两种粒度，一年一屏，顶栏可切年份（1900–2100）
- **四类记录**：生日、纪念日、节日、其他；支持每年循环与一次性事件
- **不记得年份**：只记月和日也能存，不计算年龄，任何年份都能看到
- **当天信息**：点任意日期查看当天全部记录，可直接编辑、删除或补一条
- **提醒**：每天固定时间检查，右下角弹出提醒卡片，支持提前 1 / 3 / 7 天
- **托盘常驻**：关闭窗口收进托盘；开机自启可选（默认关闭，静默进托盘）
- **外观可调**：滚动条宽度与深浅、滚轮步长、滑行时长、提醒时间

## 界面

| 添加（速度拨号） | 当天信息 |
|---|---|
| ![速度拨号](docs/dial.png) | ![当天信息](docs/info.png) |

![设置](docs/settings.png)

## 运行

需要 Windows 10 / 11 + [.NET 10 桌面运行时](https://dotnet.microsoft.com/download/dotnet/10.0)。

发布产物是单个 `Memory.exe`，双击即可。从源码运行：

```powershell
dotnet run --project src/Memory.App
```

## 构建与测试

```powershell
dotnet build Memory.sln -c Debug
dotnet test tests/Memory.Core.Tests
```

## 打包

```powershell
dotnet publish src/Memory.App/Memory.App.csproj -c Release -r win-x64 `
  --self-contained false `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=none `
  -o publish/win-x64
```

产物约 **2.4 MB**，依赖 .NET 10 桌面运行时。如果要发给没装运行时的人，把 `--self-contained false` 换成 `true`，体积会涨到几十 MB。

## 版本

两级规则：

- **小改动**：每个提交升补丁号，v1.1.0 → v1.1.1 → v1.1.2
- **正式发版**：升次版本号并把补丁号归零，v1.1.x → v1.2.0

版本号写在 `src/Memory.App/Memory.App.csproj` 的 `<Version>`，exe 属性里的文件版本、产品版本都取自这里。日常开发用 `dotnet run`，安装目录里的 exe 只在正式发版时更新。

## 数据在哪

全部在 `%APPDATA%\Memory\`：

| 文件 | 内容 |
|---|---|
| `memory.db` | SQLite 数据库，所有记录 |
| `settings.json` | 外观与提醒设置（改过设置才会生成） |
| `reminder-state.json` | 当天是否已提醒，用于去重 |

备份就是复制这个目录。删掉 `settings.json` 会回到默认外观，删掉 `reminder-state.json` 可以在同一天重新触发提醒。

## 项目结构

```
Memory/
├─ src/
│  ├─ Memory.App/        WPF 界面：日历、编辑器、提醒窗、托盘、设置
│  ├─ Memory.Core/       模型与日期引擎（周年、闰日、提醒规则）
│  └─ Memory.Data/       SQLite 仓储
├─ tests/
│  └─ Memory.Core.Tests/ 日期引擎单测
├─ docs/                 截图
└─ 方案.md               技术方案与取舍记录
```

日期规则（闰年 2 月 29 日顺延、提前提醒命中、一次性事件边界）都集中在 `Memory.Core/Services/AnniversaryCalculator.cs`，由单元测试覆盖。

## 已知限制

- 提醒只在程序运行时生效（收进托盘也算）。没有后台服务或计划任务，建议配合开机自启使用。
- 农历未实现，模型里预留了 `IsLunar` 字段。
- 单机单用户，没有云同步。
- 同一时间只允许一个实例运行。

## License

[MIT](LICENSE)
