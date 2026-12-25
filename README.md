# ContainerFlow 1.6.6

> [!WARNING]
> **Stop using the 1.6.4 client.** An initialization error can prevent the F9 menu from loading. Upgrade to 1.6.6. The 1.6.4 server DLL is unchanged and is still the correct version.
>
> **请停用 1.6.4 客户端。** 初始化错误可能导致 F9 菜单无法打开。请升级至 1.6.6。服务端仍使用 1.6.4，无需另找新版。

## SPT 5.0 · Downloads / 下载

- [New install / 全新安装](https://github.com/neal-real/ContainerFlow/raw/refs/heads/main/v1.6.6/ContainerFlow-1.6.6-SPT5-GameRoot.zip)
- [Upgrade / 保留配置升级](https://github.com/neal-real/ContainerFlow/raw/refs/heads/main/v1.6.6/ContainerFlow-1.6.6-SPT5-Upgrade.zip)
- [Source / 源码](v1.6.6/) · [Source ZIP / 源码包](v1.6.6/ContainerFlow-1.6.6-Source.zip)

1.6.6 fixes the client loading issue and widens the F9 panel to fit all nine tabs. Close the game and server, back up your profile and configuration, then merge the two folders from **one** package into your SPT root. The upgrade package leaves `boxes.json` intact.

1.6.6 修复了客户端加载问题，加宽 F9 面板以显示全部九个选项卡。关闭游戏和服务端，备份存档与配置。选择一个安装包，将其中的 `BepInEx` 和 `SPT_Runtime` 合并到 SPT 根目录。已有用户请用升级包，避免覆盖 `boxes.json`。

A bilingual stash editor for local, offline SPT 5.0. Open the Gear tab with your personal stash visible and press **F9**. Switch between English and Chinese in the upper right. F12 changes the hotkey.

Edit container dimensions and empty weight, item weight, carry thresholds, stamina, skills, health, flea market limits and trader standing. Seasonal toggles are experimental. Save changes and restart both the local server and game.

**Back up your profile and settings. Empty expanded containers before shrinking them, disabling the mod or uninstalling it.** Changes can affect saved profiles and other characters on the same server.

## 安装与使用

适用于本机离线 SPT 5.0。进入角色装备页，显示个人仓库后按 **F9**。右上角可切换中英文。可修改容器、负重、耐力、技能、血量、跳蚤市场与商人好感。保存数值后重启服务端和游戏。

请先备份存档和配置。缩容、停用或卸载前务必清空扩容的箱子。仓库提供源码，GitHub 的源码压缩包不能直接安装。

## Build from source

For 1.6.6, see [build notes](v1.6.6/README.md).

### Legacy build instructions

Use the .NET 10 SDK and a matching local SPT 5.0 installation. Start the game once to generate IL2CPP interop assemblies. Keep local dependencies out of version control.

1. Populate `refs/client/` with managed references from BepInEx/core and BepInEx/interop. Include BepInEx.Core, BepInEx.Unity.IL2CPP, 0Harmony, Il2CppInterop.Runtime, Assembly-CSharp, CoreServices, UnityEngine.CoreModule, IMGUIModule, InputLegacyModule, TextRenderingModule, UIModule, UI and their referenced game and interop assemblies. Avoid duplicate assemblies and framework DLLs.
2. Populate `refs/server/` with SPTarkov.Server.Core.dll, SPTarkov.DI.dll, SemanticVersioning.dll and any managed dependencies from the matching server.
3. Run from the repository root.

```sh
dotnet build ContainerFlow.csproj -c Release -p:Part=Client -o bin/client
dotnet build ContainerFlow.csproj -c Release -p:Part=Server -o bin/server
```

Copy `bin/client/ContainerFlowMenu.dll` to `BepInEx/plugins/ContainerFlow/`. Copy `bin/server/ContainerFlow.dll` and `boxes.json` to `SPT_Runtime/user/mods/ContainerFlow/`. Preserve existing custom mappings. Keep Restore.html outside the game for optional local configuration recovery.

## Build history and verification

The 1.6.0 test package pairs client 1.6.0 with unchanged server 1.5.2. Panel.cs is the integrated client source. The distributed test client was produced by adding Language.cs to the previous 1.5.2 client with LanguagePatch.cs. To inspect that build path, use the original 1.5.2 client as base.dll or build its source with the Legacy target. Work in a separate directory containing the source files and Mono.Cecil.dll (0.11.1). Use Mono mcs and mono.

```sh
dotnet build ContainerFlow.csproj -c Release -p:Part=Legacy -o bin/legacy
cp bin/legacy/ContainerFlowMenu.dll base.dll
mcs -target:library -out:lang.dll Language.cs
mcs -r:Mono.Cecil.dll -out:patch.exe LanguagePatch.cs
mono patch.exe ContainerFlowMenu.dll
mcs -out:test.exe LanguageTest.cs
echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' > test.runtimeconfig.json
dotnet test.exe "$PWD/ContainerFlowMenu.dll"
```

The patch assigns a new module ID, so binary hashes can differ. The language test checks translations and preference persistence. A clean SDK build with game references has not been verified here. The MIT license covers the mod code only.
