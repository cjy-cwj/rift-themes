# Rift Themes

![霜隙、潮汐和星轨三款动态桌面主题](docs/preview.jpg)

**[下载 Windows 版](https://github.com/cjy-cwj/rift-themes/archive/refs/heads/main.zip)**　·　[看 13 秒动效预览](docs/motion.webp)　·　[安装与还原](#安装与还原)　·　[开发说明](#开发说明)

给 Codex、DeepSeek Harness 和 Antigravity 做的三款非官方 Windows 桌面主题。开场持续约 1.88 秒，直接从原来的应用图标启动即可。进入会话后，主视觉会让出阅读区。

| 客户端 | 主页 | 开场 |
| --- | --- | --- |
| **Codex · 霜隙** | 极光、雪山与银发龙娘。冰晶随光线闪烁，龙尾摆动，角色会对指针位置做出反应。 | 一道斜切撕开冰面，碎片向两侧旋出。 |
| **DeepSeek Harness · 潮汐** | 蓝发女孩骑着大肥鱼，鲸尾摆动，气泡与鱼群穿过沉水遗迹。 | 三层浪峰向上退去，露出深海。 |
| **Antigravity · 星轨** | 异色瞳哈吉米坐在月牙上，背后是观星台、流星与旋转的星环。 | 星门从中心展开，金色轨迹绕过画面。 |

<details>
<summary>展开动效预览</summary>

![三款主题开场与角色待机动效](docs/motion.webp)

预览由同一套 Windows 绘制代码导出。实际使用时，开场最后会淡出到对应客户端。
</details>

## 安装与还原

适用 Windows 10 / 11 x64，需 .NET Framework 4.8。普通用户即可安装。构建使用系统 C# 编译器，无需单独安装 Visual Studio、Node.js 或 FFmpeg。

1. 先打开一次想美化的客户端，完成初始化并保存工作。为了让新配置立即生效，建议安装前退出对应客户端。
2. 下载并**完整解压 ZIP**，双击 `Install.cmd`。它会在本地编译，默认只处理检测到的客户端，在开始菜单添加 **Rift Themes**。首次安装还会创建当前用户的登录启动快捷方式。
3. 用原来的图标打开应用。Codex 进入新会话后显示龙娘。DSH 的插画位于新会话标题上方。Antigravity 需要在 **设置 → 外观 → 深色主题 → 预设** 选择 **Rift · 星轨**。

左键单击托盘图标或运行 `Preview.cmd` 打开预览，右键可逐个重播、固定小龙娘、暂停 Windows 动效或关闭登录启动。退出预览窗口后托盘仍在运行。

**还原**　先在 Antigravity 选择其他预设，再运行解压目录的 `Uninstall.cmd`，重新打开客户端。卸载器只移除本包管理的文件与启用项，遇到手动改动会保留相应设置。请保留解压目录，或重新下载同版本源码执行卸载。

### 只安装其中一款

在解压目录打开命令行，按需运行其中一条。可组合多个客户端参数。重装某一款不会移除其他已安装主题。

```bat
Install.cmd --codex
Install.cmd --dsh
Install.cmd --antigravity
Install.cmd --codex --dsh --no-startup
```

`--no-startup` 关闭登录启动，`--startup` 重新启用。关闭后，需要先打开 **Rift Themes** 才会有 Windows 开场和 Codex 动态插画。DSH 的插件和 Antigravity 的壁纸独立运行。

## 工作方式与限制

- **Windows 特效** 使用无焦点、鼠标可穿透的透明窗口。新窗口进入前台或从最小化恢复时触发。普通窗口切换不会反复播放。开场覆盖原生加载画面，冷启动较慢时仍可能短暂看到原加载图标。启用系统高对比度或关闭系统动画会限制动效。
- **Codex** 只调整 `config.toml` 中的深色外观选项。主页插画依靠输入区的位置判断可用空间。窄窗口、浮层、输入区移到页面底部或控件不可用时会收起。可在托盘菜单选择「固定小龙娘到 Codex 右上角」。该模式也会在对话页显示。
- **DSH** 使用 desktop 配置中的客户端插件 `dsh-rift-tide` 和带标记的 `cordis.patch.yml` 条目。保留已有插件。若升级后宿主改变页面结构，主页定位可能需要适配。
- **Antigravity** 使用[主题插件](https://antigravity.google/docs/themes/)的配色、语法高亮与 SVG 壁纸。安装路径为 `~/.gemini/config/plugins/rift-orbit`。若预设没有出现，完整退出并重新启动 Antigravity。
- **本地数据** 存放在 `%LOCALAPPDATA%\RiftThemes`。程序检查前台进程、窗口尺寸、控件几何信息与指针位置，不读取对话正文、键盘输入或屏幕图像。主题不修改应用安装包，不注入进程，不监听调试端口，也不向外发送数据。

## 开发说明

| 路径 | 用途 |
| --- | --- |
| [windows](windows) | WPF 渲染、开场、前台与布局识别、控制面板及安装还原 |
| [dsh](dsh) | 客户端模块、鲸鱼 SVG、样式和插件清单。安装时自动组装独立的 `client.js` |
| [antigravity](antigravity) | 可直接加载的主题插件，包含主页和对话壁纸 |
| [media](media) · [design](design) | 透明角色图、背景、星轨源模板、图标与[美术说明](design/art.md) |
| [tests](tests) · [tools](tools) | 隔离安装测试、渲染断言与预览导出工具 |

- `Build.cmd` 在 `build` 下生成 `RiftThemes.exe`，不会写入客户端设置。
- `Test.cmd` 编译并在独立临时目录测试安装、升级、还原、不同显示缩放和动画帧。若系统有 Node.js，还会检查组装后的 DSH 模块语法。
- 修改星轨源模板后执行 `node tools/build-sky.mjs`，生成随仓库分发的 `antigravity/assets/home.svg`。
- `tools\Render.cmd` 生成封面。在 PATH 中有 FFmpeg 时，`tools\Render.cmd ffmpeg` 还会生成 `build\preview.mp4`。运行下方命令可由视频生成 README 动图。

```bat
ffmpeg -y -i build/preview.mp4 -vf "fps=12,scale=640:360:flags=lanczos" -loop 0 -c:v libwebp_anim -q:v 71 -compression_level 4 -an docs/motion.webp
```

开发时如需诊断，先退出托盘程序，再启动已安装的 `RiftThemes.exe --tray --diagnostics`。统计写入同一用户的 `%LOCALAPPDATA%\RiftThemes\opening.log`，包括时间、目标程序类型、进程号、窗口尺寸、可见采样和绘制帧数。普通启动默认不记录。详见[实测说明](docs/verification.md)。
