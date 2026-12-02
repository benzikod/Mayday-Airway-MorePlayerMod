# Mayday Airways 正式版 Mod 安装指南

适用 Steam 正式版（Windows x64、Mono），不适用 Demo。压缩包自带共享运行环境，不需要 BepInEx，也不需要手动改配置。

## 安装

1. 退出游戏，在 Steam 中右键游戏，选「管理 → 浏览本地文件」。
2. 将 ZIP 的**内容**解压到 `MaydayAirways.exe` 所在目录，保留 `MaydayMods` 子目录。不要把 ZIP 解压成额外一层目录。
3. 从 Steam 正常启动游戏。

两个单独包可以任选一个，也可以按任意顺序解压到同一目录。两个包里的共享文件完全相同，提示覆盖时可选覆盖。两项都要安装时，也可以直接用双 Mod 合集。

已装旧版 MorePlayer 或 Broadcast 的玩家可直接用新版覆盖；位于游戏根目录的旧插件 DLL 不会再被加载，可自行移除。若之前装的是其他独立 Doorstop 插件，请先备份旧 `doorstop_config.ini`；新版不会自动加载其他独立旧插件。

## 使用

- **MorePlayer**：房主在游戏内按 `Esc`，通过「房间人数上限」修改上限。其他玩家可用同版本原版游戏加入，不用安装。
- **Broadcast**：房主安装后，可在多人房间关闭菜单并按 `Enter` 输入文字，再按 `Enter` 发送或按 `Esc` 取消。没有安装的玩家也能看到游戏原生公告；客机也需要安装 Broadcast 才能打字发送，且房主必须安装 Broadcast 才能转发。

## 日志和卸载

- `MaydayModLoader.log` 记录每个插件入口是否调用成功；插件各自的 `MorePlayer.log` 和 `MaydayBroadcast.log` 出现 `READY` 才表示各自初始化完成。
- 只卸载一个 Mod 时，退出游戏并删除 `MaydayMods` 中对应的 `MorePlayer.dll` 或 `MaydayBroadcast.dll`，其他 Mod 不受影响。
- 卸载全部时，可以移除本包的 `MaydayMods`、`MaydayModLoader.dll`、`winhttp.dll`、`.doorstop_version` 和 `doorstop_config.ini`；若有原来的 Doorstop 配置，再恢复备份。游戏原版 EXE 和数据文件不要删除。

## 第三方组件

包内的 `winhttp.dll` 来自 [Unity Doorstop 4.5.0](https://github.com/NeighTools/UnityDoorstop/releases/tag/v4.5.0)，未经修改。许可见 `LICENSE-UnityDoorstop.txt`，对应源码可从同一 Mod 发布页或 [Unity Doorstop 4.5.0 源码](https://github.com/NeighTools/UnityDoorstop/tree/v4.5.0) 获取。
