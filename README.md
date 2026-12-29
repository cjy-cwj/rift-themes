# Rift Themes

![霜隙、潮汐和星轨三款动态桌面主题](docs/preview.jpg)

**[下载 Windows 版](https://github.com/cjy-cwj/rift-themes/archive/refs/heads/main.zip)**　·　[装扮 Codex 主页](#codex-主页装扮)　·　[看三款开场](docs/motion.webp)　·　[安装与还原](#安装与还原)　·　[开发说明](#开发说明)

给 Codex、DeepSeek Harness 和 Antigravity 做的三款非官方 Windows 桌面主题。直接用原来的图标启动应用，约 1.88 秒的开场在每次新启动时最多自动播放一次。进入会话后，主视觉会让出阅读区。

| 客户端 | 主页 | 开场 |
| --- | --- | --- |
| **Codex · 霜隙** | 雪白冰蓝底色、冰宫和银发龙娘。自定义背景、角色、GIF 与八项动态效果。 | 一道斜切撕开冰面，碎片向两侧旋出。 |
| **DeepSeek Harness · 潮汐** | 蓝发女孩骑着大肥鱼，鲸尾摆动，气泡与鱼群穿过沉水遗迹。 | 三层浪峰向上退去，露出深海。 |
| **Antigravity · 星轨** | 异色瞳哈吉米坐在月牙上，背后是观星台、流星与旋转的星环。 | 星门从中心展开，金色轨迹绕过画面。 |

<details>
<summary>展开动效预览</summary>

![三款主题开场与角色待机动效](docs/motion.webp)

预览由同一套 Windows 绘制代码导出。实际使用时，开场最后会淡出到对应客户端。
</details>

## Codex 主页装扮

[![Rift Themes 主页装扮面板，晴雪之境和八个可叠加的效果](docs/studio.png)](docs/studio.webp)

[看 13 秒装扮演示](docs/studio.webp)　·　[查看高清面板](docs/studio.png)

打开 **开始菜单 → Rift Themes → Codex**，或右键托盘图标选择 **自定义 Codex 主页**。面板上方是实时预览。点击 **应用到主页** 或按 **Ctrl + S** 保存。更换插画和特效不需要重启。初次安装或从 1.0 升级后，原生界面的新底色可能需要完整退出并重新打开 Codex 才可见。

| 想要的效果 | 在面板里这样做 |
| --- | --- |
| 雪白冰蓝 | 选「晴雪之境」和「冰晶龙娘」。想再白一些就调低「背景浓度」，或选「纯色」。 |
| 自己的壁纸和角色 | 分别点「导入背景」和「导入角色」。也可以先选「移动背景」或「移动角色」，把文件拖到预览上。透明 PNG 和 GIF 适合做角色。 |
| 调位置和大小 | 拖动选中的图层，用滚轮缩放。背景放大后可以重新取景。「完整显示」保留整张图。「复位」把当前图层恢复到初始构图。 |
| 混搭特效 | 飘雪、冰晶、星环、流星、极光、涟漪、浮动和跟随可分别开关。试试「月夜冰宫」加「轻雪」，或者隐藏角色，只保留背景和飘雪。 |
| 停住画面 | 「全关」关闭附加特效。把「动效速度」调到 0 还能暂停导入的 GIF。右上角偏好设置能单独关闭开场。 |
| 切换多套方案 | 用「导出方案」保存为 `.rift`，再用「导入方案」或拖入预览区打开。导入后仍可调整，点击应用才会改变主页。 |

在预览区点一下后，可以用方向键微调，按住 Shift 增大步长。加减号调整缩放，Home 复位当前图层。「撤销修改」或 Ctrl + Z 回到上次应用的整套方案。「恢复默认」再应用会清除当前方案内缓存的自定义图，原文件不变。

**图片与隐私**　推荐 PNG、JPG 和 GIF。单个文件最大 48 MB，静态图最多 6400 万像素。GIF 最多 240 帧，过大的动图会缩小或提示换用较小文件。WebP 取决于 Windows 图像解码器，动图请用 GIF。程序只保存解码后的图片与设置，不记录原路径和照片 EXIF。已应用的方案保存在 `%LOCALAPPDATA%\RiftThemes\home.rift`，源图移动后仍可使用。卸载会保留这个文件，方便重装。导出的方案**包含正在使用的自定义图片**，分享前请检查画面。

## 安装与还原

适用 Windows 10 / 11 x64，需 .NET Framework 4.8。普通用户即可安装。构建使用系统 C# 编译器，无需单独安装 Visual Studio、Node.js 或 FFmpeg。

1. 先打开一次想美化的客户端，完成初始化并保存工作。为了让新配置立即生效，建议安装前退出对应客户端。
2. 下载并**完整解压 ZIP**，双击 `Install.cmd`。它会在本地编译，默认只处理检测到的客户端，在开始菜单添加 **Rift Themes**。首次安装还会创建当前用户的登录启动快捷方式。
3. 用原来的图标打开应用。Codex 进入新会话后显示龙娘。DSH 的插画位于新会话标题上方。Antigravity 需要在 **设置 → 外观 → 深色主题 → 预设** 选择 **Rift · 星轨**。

左键单击托盘图标或运行 `Preview.cmd` 打开预览，右键可逐个重播、固定角色、暂停 Windows 动效或关闭登录启动。退出预览窗口后托盘仍在运行。

**从 1.0 / 1.1 更新开场**　下载新版并解压，在解压目录运行 `Install.cmd --runtime-only`。它会更新共用的 Windows 特效程序，保留三款客户端的配置、已导入的图片、动效选项和登录启动偏好。更新后，已经打开的客户端可以继续使用。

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

## 什么时候会播放开场

- **正常打开应用**　新进程在启动后 15 秒内首次稳定进入前台时，播放一次。完全退出客户端再打开，会有新的开场。关闭窗口后若客户端还留在托盘，重新打开窗口就会直接回到应用。
- **切换窗口**　最小化还原、切换桌面、打开菜单或同一进程新建窗口都不会重播。开场中途切走，动画就结束，回来时不会接着播。
- **登录和恢复**　登录自启的前 12 秒内启动的客户端保持静默，即使是这段时间内手动打开的也一样。启动特效程序之前已经运行的客户端、休眠期间恢复的窗口都不会补播。
- **手动控制**　在偏好设置里关闭「应用启动时播放一次」即可单独停用自动开场。打开面板、切换三个主题标签只显示预览。点「重播」可在面板里单独观看。

## 工作方式与限制

- **Windows 特效** 使用无焦点、鼠标可穿透的透明窗口。按客户端、进程号和进程启动时间识别一次启动，只在目标窗口处于前台时显示。开场覆盖原生加载画面，冷启动较慢时仍可能短暂看到原加载图标。启用系统高对比度或关闭系统动画会限制动效。
- **Codex** 通过 `config.toml` 中的 `appearanceTheme` 和 `appearanceLightChromeTheme` 使用浅色外观。雪白底色 `#F3FAFF`、深蓝文字 `#142F50` 和强调色 `#1476CE` 作用于整个客户端。升级会保留 1.0 的深色方案和还原记录。装扮面板只改变新对话输入区上方的插画和特效，撕裂开场保持独立。插画依靠输入区的位置判断可用空间。窄窗口、菜单浮层、输入区靠近底部或控件不可用时会收起。托盘菜单的「把角色固定在 Codex 右上角」可在对话页继续显示角色。重新应用主页方案会退出固定模式。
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
- `Test.cmd` 编译并在独立临时目录测试安装、升级、还原、开场触发与取消、不同显示缩放和动画帧。若系统有 Node.js，还会检查组装后的 DSH 模块语法。
- `tools\StudioPreview.cmd` 从正式控件导出 `docs/studio.png` 和 `build/snowday.png`。传入 `ffmpeg` 或其完整路径会额外生成 13 秒的 `build/studio.mp4`，只使用内置方案。
- 修改星轨源模板后执行 `node tools/build-sky.mjs`，生成随仓库分发的 `antigravity/assets/home.svg`。
- `tools\Render.cmd` 生成封面。在 PATH 中有 FFmpeg 时，`tools\Render.cmd ffmpeg` 还会生成 `build\preview.mp4`。运行下方命令可由视频生成 README 动图。

```bat
ffmpeg -y -i build/studio.mp4 -vf "fps=12,scale=832:572:flags=lanczos" -loop 0 -c:v libwebp_anim -q:v 78 -compression_level 4 -an docs/studio.webp
ffmpeg -y -i build/preview.mp4 -vf "fps=12,scale=640:360:flags=lanczos" -loop 0 -c:v libwebp_anim -q:v 71 -compression_level 4 -an docs/motion.webp
```

开发时如需诊断，先退出托盘程序，再启动已安装的 `RiftThemes.exe --tray --diagnostics`。统计写入同一用户的 `%LOCALAPPDATA%\RiftThemes\opening.log`，包括时间、目标程序类型、进程号、播放或跳过原因、窗口尺寸、可见采样和绘制帧数。普通启动默认不记录。详见[实测说明](docs/verification.md)。
