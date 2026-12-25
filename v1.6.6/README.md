# ContainerFlow 1.6.6 | SPT 5.0
基于 ContainerFlow 1.6.0 发布包，保留正式发布的 GUID、作者、配置键和原有容器功能。客户端与服务端各自独立。
## 从 C# 构建
使用 .NET 10 SDK，在本目录执行以下命令。游戏和框架的依赖 DLL 由本机同版本安装提供。
1. 将 Client/ContainerFlowMenu.csproj 列出的程序集从 BepInEx/core、BepInEx/interop 及对应本机依赖目录复制到 Client/refs。缺少传递依赖时添加其引用。
2. 将 SPTarkov.Server.Core.dll、SPTarkov.DI.dll、SemanticVersioning.dll 及依赖放入 Server/refs。
3. 执行 `dotnet build Client/ContainerFlowMenu.csproj -c Release` 和 `dotnet build Server/ContainerFlow.csproj -c Release`。只取各自 bin/Release/net10.0 下的主 DLL，配合发布包的 boxes.json 使用。
## 分区与版本
客户端 1.6.6，服务端 1.6.6。Settings 以名称匹配。原容器 25–60，安全箱 61–77，背包 78–150，自定义 151，技能 152–208，跳蚤 209–210。模板清单在 Tools/grids.tsv，列依次为配置键、模板 ID、从零开始的分区索引、原始列数和行数。面板编号从 1 开始。多分区名称中第一个尺寸是原始参考，末尾为打开界面时获取的服务端尺寸。名称作为配置键，请勿随意修改。
服务端 GearGrids.Extend 在内存内补充映射，无需覆盖 boxes.json。Token 给分区索引加正号，标记仅修改尺寸。此标记只用于内部传参。旧容器和自定义数据沿用原逻辑。独立的全局重量开关保持生效。
## 本次 DLL 和验证
环境缺少完整游戏依赖。DLL 使用 Mono.Cecil 0.11 从正式发布分支的客户端 1.6.3 和服务端 1.6.2 增量更新，未在游戏内验证。Tools 下 ClientUpdate、ServerUpdate 仅为生成上一版的历史程序。不要将其直接用于 1.6.4。
在独立目录用 Mono mcs 将 Client/GearUi.cs 和 Server/GearGrids.cs 一起编成 Gear.dll，编译 Tools/GearBuild.cs 时引用 Mono.Cecil.dll。运行 mono GearBuild.exe 上版DLL 新版DLL Tools/grids.tsv，两端各一次，输出使用独立目录并保留原文件名。只适用于指定版本。由源码直接编译不需要运行此工具。
Tools/GearTest.cs 用于独立测试。仅在临时目录用 Isolate.cs 替换测试副本的路径定位类型，以免依赖 BepInEx。建立模拟 BepInEx/plugins/ContainerFlow 和 BepInEx/config 目录，后者的 ContainerFlow.settings.ini 只写入武器箱 = 20 20 1、同时上架上限 = 168 两行。以 .NET 10 运行 GearTest，参数依次为客户端测试副本、服务端 DLL、grids.tsv。测试会写配置，不要在游戏目录运行测试。该副本不用于安装。

## 1.6.5 客户端修复
发布补丁使用 Tools/Repair.cs 和 Mono.Cecil 0.11 从原始 1.6.4 客户端生成。运行 Repair.exe 原DLL路径 新DLL路径 fix。仅修正 body 长度及客户端版本。GearBuild.cs 已限制为仅扩展字符串数组。当时的服务端版本为 1.6.4。
测试时在独立临时目录运行 Repair.exe 新DLL路径 测试DLL路径 test，再用 .NET 10 运行 WindowTest.exe 测试DLL路径。test 只用于隔离游戏依赖，生成物不可安装。

## 1.6.6 面板加宽
完整包和升级包均包含客户端与服务端。使用 Tools/Layout.cs 和 Mono.Cecil 0.11 执行 Layout.exe 原1.6.5客户端路径 新1.6.6客户端路径 fix。旧 GearBuild.cs 只用于生成上一版中间文件。Panel.cs 已同步新布局。服务端基于 1.6.4，仅同步模组声明、程序集及文件版本为 1.6.6，功能不变。
