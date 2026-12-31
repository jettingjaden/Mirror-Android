# 映窗 Mirror v8

在 Windows 上查看和操作 Android 手机。工作台提供设备管理、投屏设置、动态壁纸和本机 MCP 接口。

## 下载与启动

从 [v8.0.0 发布页](https://github.com/jettingjaden/Mirror-Android/releases/tag/v8.0.0) 下载 **Mirror-v8-Windows-Android.zip**，完整解压后打开 Mirror-v8 目录中的 `Mirror.exe`。合包已含 scrcpy 5.1 和 ADB。需要 Windows 10/11 x64、.NET Framework 4.8 和 Microsoft Edge WebView2 Runtime。

- **USB 投屏**　手机开启 USB 调试，连接数据线并确认授权。在「设备」中选中手机，按需调整「投屏」中的画质、声音和键鼠选项，再开始投屏。此方式无需安装 APK。
- **无线调试**　在同一可信网络中，使用手机无线调试页面的配对地址和配对码完成配对，再用连接地址连接。配对端口和连接端口可能不同。
<div align="center">

# 映窗 Mirror

**在 Windows 上查看和操作 Android 手机**

[**下载 v8.0.0 完整包 ↓**](https://github.com/jettingjaden/Mirror-Android/releases/download/v8.0.0/Mirror-v8-Windows-Android.zip)　·　[版本说明](https://github.com/jettingjaden/Mirror-Android/releases/tag/v8.0.0)　·　[手机端指南](mobile/README.md)　·　[开发路线图](ROADMAP.md)

<img src="docs/images/workspace.jpg" width="100%" alt="映窗 v8 设备页，展示 USB、无线和 VPN 连接入口及投屏状态">

</div>

用 USB 或 Wi-Fi 连接手机，在电脑上用键鼠操作、播放手机声音、保存截图。常规投屏无需安装手机 App，也可以通过本机 MCP 让智能体协助操作。

## 第一次投屏

**运行环境**　Windows 10 / 11 x64、.NET Framework 4.8 和 Microsoft Edge WebView2 Runtime。

1. **启动映窗**　下载并完整解压 [Mirror-v8-Windows-Android.zip](https://github.com/jettingjaden/Mirror-Android/releases/download/v8.0.0/Mirror-v8-Windows-Android.zip)，打开 `Mirror-v8` 文件夹，双击 `Mirror.exe`。包内已含 scrcpy 5.1 和 ADB。
2. **连接手机**　在手机的「开发者选项」中开启「USB 调试」，用数据线连接电脑，在手机上确认调试授权。
3. **开始投屏**　在「设备」页选中手机，点击「开始投屏」。要改画质或声音，先停止投屏，再进入「投屏」页调整。

<details>
<summary><b>改用 Wi-Fi 或 VPN 连接</b></summary>

让电脑和手机接入同一可信网络。跨网络使用时，先连接两端可互通的 VPN。

1. 在 Android 11 或更新版本上打开「无线调试」，选择「使用配对码配对设备」。
2. 在映窗点击「无线 / VPN 连接」，输入手机弹窗中的配对地址、端口和六位码，点击「配对设备」。
3. 返回手机「无线调试」主页，使用页面上的 IP 地址和**连接端口**连接。它通常与刚才的配对端口不同。

</details>

## 画面、声音与外观

| 投屏 · 画面与声音 | 个性化 · 主题与壁纸 |
| :--- | :--- |
| ![画质预设为均衡 1080p、60 帧，声音在电脑播放](docs/images/projection.jpg) | ![蓝、青、紫、橙四种工作台强调色](docs/images/theme.jpg) |
| 用预设快速切换画质，或在高级设置里单独调整分辨率、帧率、码率和缓冲。 | 自选强调色与背景明暗，也能导入 MP4、WebM 或 GIF 作为工作台动态壁纸。 |

电脑播放手机声音需要 Android 11 或更新版本。手机和电脑同时播放需要 Android 13 或更新版本，部分应用会限制音频采集。

## 可选的 Android 手机端

如果只想在浏览器中查看手机画面，可安装完整包内的 `mobile/MirrorCompanion-v1-debug.apk`。这是适用于 Android 8+ 的测试版，约 5 帧/秒，支持基础手势，不传输声音。开启控制需要在手机上手动授权无障碍服务。

> [!WARNING]
> 手机端测试版通过 HTTP 传输画面。仅在可信局域网或 VPN 内使用，切勿公开含密钥的连接地址，也不要把 8848 端口映射到公网。详见[手机端使用说明](mobile/README.md)。

## 接入本机 MCP

打开映窗的「MCP」页，点击「复制 Codex 配置」，将配置加入客户端并重新加载。使用时保持映窗运行，`MirrorMcp.exe` 通过当前 Windows 用户的本机命名管道与工作台通信。

| 操作 | 工具 |
| :--- | :--- |
| 查看投屏状态、列出设备 | `mirror_status` · `mirror_devices` |
| 连接已配对的无线设备 | `mirror_connect` |
| 开始或停止投屏 | `mirror_start` · `mirror_stop` |
| 将手机截图保存到「图片/Mirror」 | `mirror_screenshot` |

<details>
<summary><b>从源码构建</b></summary>

在 Windows 命令提示符中进入仓库根目录，依次运行以下命令。

```bat
build.cmd
dist\setup-engine.cmd
dist\Mirror.exe
```

第一步编译桌面程序和 MCP 服务，第二步下载并校验 [scrcpy](https://github.com/Genymobile/scrcpy)。Android 端独立构建，用 Android Studio 打开 [mobile](mobile/) 目录即可。

仓库包含 WebView2 x64 加载器和托管依赖。请参阅[项目许可](LICENSE)和 [WebView2 许可](WebView2-LICENSE.txt)。

</details>

不同设备上的声音转发、手机端授权与手势、VPN 连通性和动态壁纸播放仍待验证。详见[开发路线图](ROADMAP.md)。

## 本机 MCP

先打开映窗，再将解压目录中的 `MirrorMcp.exe` 作为 stdio 服务注册到客户端。支持查询状态、列出设备、连接、启动、停止和截图。截图保存在当前用户的「图片/Mirror」目录。

## 从源码构建

在 Windows 运行 `build.cmd` 编译桌面程序和 MCP 服务，再运行 `dist\setup-engine.cmd` 下载并校验 scrcpy。仓库包含 WebView2 的 x64 加载器和托管依赖，许可见 [WebView2-LICENSE.txt](WebView2-LICENSE.txt)。手机端独立构建，用 Android Studio 打开 `mobile` 目录。

真机投屏、声音、手机端授权与手势、VPN 连接和动态壁纸播放仍待验证。详见[路线图](ROADMAP.md)。
