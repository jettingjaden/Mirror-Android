# 映窗 Mirror v8

在 Windows 上查看和操作 Android 手机。工作台提供设备管理、投屏设置、动态壁纸和本机 MCP 接口。

## 下载与启动

从 [v8.0.0 发布页](https://github.com/jettingjaden/Mirror-Android/releases/tag/v8.0.0) 下载 **Mirror-v8-Windows-Android.zip**，完整解压后打开 Mirror-v8 目录中的 `Mirror.exe`。合包已含 scrcpy 5.1 和 ADB。需要 Windows 10/11 x64、.NET Framework 4.8 和 Microsoft Edge WebView2 Runtime。

- **USB 投屏**　手机开启 USB 调试，连接数据线并确认授权。在「设备」中选中手机，按需调整「投屏」中的画质、声音和键鼠选项，再开始投屏。此方式无需安装 APK。
- **无线调试**　在同一可信网络中，使用手机无线调试页面的配对地址和配对码完成配对，再用连接地址连接。配对端口和连接端口可能不同。
- **手机端测试版**　合包的 `mobile` 目录包含 Android 8+ 测试签名 APK。通过 HTTP 分享画面和基础手势，仅限可信局域网或 VPN。请勿公开连接密钥或将 8848 端口映射到公网。详见[手机端指南](mobile/README.md)。

## 本机 MCP

先打开映窗，再将解压目录中的 `MirrorMcp.exe` 作为 stdio 服务注册到客户端。支持查询状态、列出设备、连接、启动、停止和截图。截图保存在当前用户的「图片/Mirror」目录。

## 从源码构建

在 Windows 运行 `build.cmd` 编译桌面程序和 MCP 服务，再运行 `dist\setup-engine.cmd` 下载并校验 scrcpy。仓库包含 WebView2 的 x64 加载器和托管依赖，许可见 [WebView2-LICENSE.txt](WebView2-LICENSE.txt)。手机端独立构建，用 Android Studio 打开 `mobile` 目录。

真机投屏、声音、手机端授权与手势、VPN 连接和动态壁纸播放仍待验证。详见[路线图](ROADMAP.md)。
