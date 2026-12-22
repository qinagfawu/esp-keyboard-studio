# ESP-KeyBoard Studio

一个面向 **ESP-KeyBoard（ESP32-S3，VID `303A` / PID `8000`，82 灯）** 的 Windows 11 自定义灯效控制器。

- 不刷写、不修改键盘固件；
- 只通过 Windows 官方 `Windows.Devices.Lights.LampArray` API 控制灯光；
- 通过 MSIX 包身份和 `com.microsoft.windows.lighting` 应用扩展注册为 Windows 动态灯光后台提供者，可以和 Windows 自带动态灯光共存。

> 本项目与 Espressif、ESP-KeyBoard 硬件的厂商/作者没有关联，也不包含键盘固件。

## 功能

- **打字涟漪**：后台轮询按键状态，按每个键的真实物理坐标扩散涟漪；按下会持续产生新的波纹，松开后快速淡出；不安装全局键盘钩子、不拦截按键、不记录文本。
- **音频频谱**：采集系统默认播放设备的 WASAPI 回环，频谱柱按键盘物理列和行做二维分布。
- **音频节拍 / 彩虹波浪 / 呼吸 / 静态颜色**。
- **共 87 种灯效**，分为几类：
  - 波浪流动：横向流光、纵向波浪、斜向波浪、中心扩散波、双波汇聚、流光河、双波干涉、螺旋旋转、彩虹扫掠、呼吸波浪、双螺旋、游走光带、激光扫描、棋盘格、整体变色；
  - 音频互动：音频频谱、低音节拍、音量脉冲、节拍涟漪、对称声波、节拍变色、双声道电平、中心频谱、音浪打字；
  - 按键互动：打字涟漪、按键火花、按键光柱、按键热力图；
  - 氛围装饰：烈焰、极光、等离子、数字雨、星空闪烁、流星、心跳、随机星点、时间显示、自定义文字；
  - 屏幕联动：屏幕镜像、屏幕主色、屏幕边缘光、屏幕氛围呼吸；
  - 更多波浪/场：风车旋转、漩涡、雷达扫描、十字光束、莫尔条纹、涟漪雨、水波荡漾、云雾流动、双缝条纹、斜线扫掠、飘雪、闪电、双波干涉、双螺旋、彩虹扫掠、呼吸波浪；
  - 更多扫描/跑马：逐行点亮、逐列点亮、逐键点亮、蛇形扫描、双向跑马灯、错相呼吸、随机脉冲、霓虹灯管、心电波形、随机色块、游走光带、激光扫描、棋盘格；
  - 更多音频：频谱瀑布、镜像频谱、倒影频谱、低音爆闪、高频闪烁、音频冷暖、音频螺旋、节拍频闪、立体声平衡、音频热力、音量脉冲、节拍涟漪、对称声波、节拍变色、双声道电平、中心频谱、音浪打字；
  - 更多按键：按键爆发、按键尾迹、按住常亮、按键行波、按键彩环、按键火花、按键光柱、按键热力图；
  - 信息/屏幕：滚动字幕、日期时间、时间显示、屏幕色相、屏幕分区、屏幕边缘光、屏幕氛围呼吸；
  - 基础：静态颜色、呼吸、熄灭。
- **自定义文字**：在界面输入英文、数字和常用符号，使用 3x5 点阵在键盘上显示；文字超过键盘宽度时自动横向滚动，滚动速度跟随动画速度滑块。
- **屏幕氛围效果**：屏幕镜像、屏幕主色；只在选择屏幕类效果时采样主显示器。
- **主题、动画速度、亮度、音频灵敏度、平滑**等设置。
- **后台运行**：托盘图标、单实例、关闭窗口隐藏到托盘；MSIX 包身份让 Windows 动态灯光可在前台/后台之间切换控制权。
- 中文 WinForms 界面。

当前**渲染/预览目标是 60 fps，写入键盘限制为 30 Hz**。键盘的 HID LampArray 只支持每报告 8 灯的 `LampMultiUpdate`，82 灯完整一帧需要 11 个特征报告；60 fps 仍会产生约 660 个报告/秒，已验证会在高亮度动态效果下导致**键盘下半部分/空格附近停止刷新**。30 Hz 写入约 330 个报告/秒，可以稳定刷新全部 82 灯。静态同色帧可以由 `LampRangeUpdate` 合并成更少报告，所以静态高亮可能仍然正常；动态多色帧才需要这个限制。键盘硬件上报的 `MinUpdateInterval` 为 10 ms，但该值不等于“任意多灯复杂帧”的可用吞吐量。

## 环境要求

- Windows 11（建议 22H2 或更新版本），已启用系统“动态灯光”；
- 支持的 ESP-KeyBoard：VID `303A`、PID `8000`，当前 82 灯布局；
- 安装需要 MSIX 包身份；直接运行 exe 不会获得后台动态灯光提供者身份。

## 安装

GitHub Releases 中提供：

- `EspKeyboardStudio.msix`
- `EspKeyboardStudio.cer`（自签名代码签名证书）

安装步骤：

1. 以管理员身份把 `EspKeyboardStudio.cer` 导入本机的“受信任的根证书颁发机构”和“受信任人”。例如：

   ```powershell
   Import-Certificate -FilePath .\EspKeyboardStudio.cer -CertStoreLocation Cert:\LocalMachine\Root
   Import-Certificate -FilePath .\EspKeyboardStudio.cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople
   ```

   也可以使用 `certlm.msc` 手动导入。

2. 安装 MSIX：

   ```powershell
   Add-AppxPackage -Path .\EspKeyboardStudio.msix
   ```

   如果系统未允许旁加载，请先在“设置 → 系统 → 开发者选项”里允许开发者模式或受信任应用。

3. 从开始菜单启动 **ESP-KeyBoard Studio**。MSIX 安装本身通常不会自动创建桌面快捷方式；可以运行仓库里的 `tools\create-desktop-shortcut.ps1` 创建。

4. 打开“设置 → 个性化 → 动态灯光”，选中键盘对应设备，确认：

   - 保持“在此设备上使用动态照明”开启；
   - 在“背景灯光控制”里把 **ESP-KeyBoard Studio** 排到第一位；
   - 关闭“前台中的兼容应用始终控制光效”。

   应用内也有“打开动态灯光设置”按钮。状态栏会显示控制权是“前台”“后台”还是“未获得”。

> 不要同时运行带 **HID LampArray Device** 检测的 OpenRGB 服务，它会和 Windows 动态灯光争用同一把键盘。

## 数据与隐私

- 应用没有遥测、上传或网络请求代码。
- 音频只在本机内存中处理；音频来源是系统默认播放设备的回环采集。
- 屏幕类效果只读取主显示器的像素；未选择屏幕效果时不会启用屏幕采样。
- 键盘检测使用后台按键状态轮询来获取按下沿，不安装全局钩子、不记录按键文本。
- 设置和日志保存在 `%LOCALAPPDATA%\EspKeyboardStudio\`；设置文件为 `settings.ini`，日志为 `app.log`。这些文件不包含在安装包或本仓库中。
- 如果使用麦克风/屏幕相关系统权限，均由 Windows 系统控制；请按自己的隐私需求授权。

## 构建

在仓库根目录运行：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

构建使用 .NET Framework 4.8 自带的 `csc.exe` 和 Windows Runtime facade 引用，不依赖 NuGet 包。产物在 `bin\EspKeyboardStudio.exe`，同时复制到 `packaging\EspKeyboardStudio.exe`。

打包为 MSIX（需要 Windows SDK 的 `makeappx.exe` 和 `signtool.exe`）：

1. 用 `build.ps1` 编译；
2. 准备 staging 目录，包含 `packaging\AppxManifest.xml`、`EspKeyboardStudio.exe`、`Assets`、`public`；
3. `makeappx pack /d <staging> /p dist\EspKeyboardStudio.msix`；
4. 用代码签名证书 `signtool sign /fd SHA256 /sha1 <cert-thumbprint> dist\EspKeyboardStudio.msix` 签名。

签名证书的 Subject 必须与 `packaging\AppxManifest.xml` 中的 `Identity/@Publisher` 一致（当前为 `CN=EspKeyboardStudio`）。如果修改了 Publisher 或包名，Package Family Name、动态灯光提供者 ID 和上面的后台优先级设置都会需要重新配置。

## 目录结构

- `src/`：WinForms 界面、LampArray 封装、WASAPI 回环、频谱分析、效果引擎、按键状态轮询。
- `packaging/`：MSIX 清单、包资源、`com.microsoft.windows.lighting` 扩展的 public 文件夹。
- `assets/app.ico`：应用和托盘图标源文件。
- `tools/`：诊断探针、开发者模式脚本、桌面快捷方式创建脚本。
- `build.ps1`：编译脚本。

## 已知限制

- 仅适配单个 ESP-KeyBoard（VID `303A` / PID `8000`）和当前 82 灯布局。
- 只采集默认播放设备；切换默认播放设备后需要重启程序。
- 屏幕效果只采样主显示器。
- 目前是自签名证书签名，不来自商业 CA；其他电脑安装前必须信任发布包中的证书。
- 按键涟漪依赖后台系统按键状态轮询，可能与部分独占全屏/特殊输入环境存在兼容性差异。
- 自定义文字受 6 行按键矩阵限制，使用 3x5 点阵；只支持英文、数字和常用符号，不支持中文。中文/其他字符会显示为 `?`。
- “开始随 Windows 启动”和“启动时最小化”设置项目前仍为预留，尚未实现。
- 项目没有包含键盘固件，也不提供固件修改。

## 许可证

本项目采用 **GNU General Public License v3.0（GPL-3.0）** 开源，完整文本见 [LICENSE](LICENSE)。

版权归 ESP-KeyBoard Studio contributors 所有。你可以依据 GPL-3.0 使用、修改和再分发本项目；再分发衍生作品时需保留许可证并公开对应源代码。
