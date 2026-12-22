# 映窗 Mirror

在 Windows 上通过 USB 或 Wi-Fi 投屏并操作安卓手机。支持声音转发、三档画质、窗口置顶，以及手机显示屏熄灭后继续投屏。

## 快速开始

1. 从 [GitHub Releases](../../releases/latest) 下载并解压 Windows x64 压缩包。
2. 首次运行 `setup-engine.cmd`，等待它从 scrcpy 官方发布页下载并校验投屏组件。
3. 双击 `Mirror.exe`。在手机上打开「USB 调试」，用数据线连接电脑并确认调试授权。
4. 在列表中选中手机，点击「开始投屏」。

需要 Windows 10 或 11 x64 和 .NET Framework 4.8。手机无需安装 App。无线调试与声音转发需要 Android 11 或更新版本。

## 无线投屏

手机和电脑先接入同一个 Wi-Fi。手机进入「开发者选项 → 无线调试 → 使用配对码配对设备」。

1. 在映窗中点「无线连接」，填入手机配对弹窗显示的 IP、端口和六位配对码，再点「配对」。
2. 回到手机「无线调试」主页，将主页显示的 IP 和端口填入第二行，再点「连接」。连接端口通常和配对端口不同。
3. 回到映窗主窗口，选中设备并开始投屏。

## 键鼠与息屏

- **跟随电脑光标**是默认模式。鼠标移入投屏画面后可点击、滚动手机，移出窗口即可操作电脑。输入文字前先点一下投屏画面。
- 小米或 Redmi 手机可以投屏但点不动时，在手机「开发者选项」中额外开启 **USB 调试（安全设置）**，重启手机再投屏。它和普通的「USB 调试」是两个开关。也可切换到「外接鼠标和键盘（兼容模式）」，该模式会捕获鼠标，单按左 `Alt` 可释放。[scrcpy 官方说明](https://github.com/Genymobile/scrcpy/blob/v5.1/README.md#prerequisites)
- 先解锁手机，勾选「手机屏幕熄灭」再开始投屏。投屏时可在画面窗口按左 `Alt+O` 熄灭手机显示，按左 `Alt+Shift+O` 重新点亮。系统锁屏仍需要正常解锁。

## 从源码构建

在 Windows 命令提示符中进入项目根目录，执行：

```bat
build.cmd
cd dist
setup-engine.cmd
Mirror.exe
```

`Mirror.cs` 包含 WinForms 界面和 scrcpy 启动配置。`build.cmd` 使用 Windows 上的 .NET Framework C# 编译器，生成 `dist\Mirror.exe`。安装脚本下载 [scrcpy v5.1 官方发行包](https://github.com/Genymobile/scrcpy/releases/tag/v5.1) 并校验 SHA-256。若网络无法下载，可手动解压官方 Windows x64 发行包，将其内含 `scrcpy.exe` 和 `adb.exe` 的文件夹命名为 `engine`，与 `Mirror.exe` 放在同一目录。

## 许可证与致谢

映窗源码使用 [MIT 许可证](LICENSE)。scrcpy 和它的依赖使用各自的上游许可，详情见官方发行包。项目参考了 [AndroidUPnPDemo](https://github.com/zaneCC/AndroidUPnPDemo) 的投屏使用场景，实时整屏镜像由 [scrcpy](https://github.com/Genymobile/scrcpy) 提供。
