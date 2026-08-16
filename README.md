# Interactive Design for Deaf and Hard-of-Hearing Audiences

### 面向聋人与听障观众的交互设计

An audio-reactive Unity research prototype that explores how musical qualities can be translated into spatial movement, light, colour, distortion, and other visual behaviours.

一个基于 Unity 的音频响应式研究原型，探索如何将音乐特征转译为空间运动、光线、色彩、形变及其他视觉行为。

> **[▶ Play the Web Experience / 在线体验](https://yousufuma.itch.io/dfmp)**  
> [Video Documentation / 视频记录](https://vimeo.com/1192306813) · [Personal Website / 个人网站](https://mahanran.com/works) · [Source Repository / 项目仓库](https://github.com/yousufuma/Interactive-Design-for-Deaf-and-Hard-of-Hearing-Audiences)

[English](#english) · [中文](#中文)

---

### Overview

**Interactive Design for Deaf and Hard-of-Hearing Audiences** is a Unity-based research prototype investigating how sound can be experienced through relationships between movement, space, light, colour, and form. Rather than treating accessibility as an additional layer applied after a work has been designed, the project uses accessibility as a starting point for interaction and audiovisual composition.

The prototype analyses audio in real time and maps selected musical properties—such as frequency distribution, amplitude, pitch, and filtering—to the behaviour of animated creatures, procedural light beams, shaders, and environmental elements. The audience can actively alter the sound and observe how these changes reshape the visual world.

The current browser build focuses on audiovisual translation. Physical vibration, serial devices, and other tactile extensions are part of the wider research direction but are not available in the WebGL experience.

### Research Context

The project asks:

> How might interactive systems communicate musical structure and affect through multiple sensory channels, without positioning sound as the only authoritative form of experience?

It explores three connected ideas:

- **Cross-modal translation:** mapping sound parameters to visual and spatial behaviours instead of treating accessibility as a textual description of sound.
- **Audience agency:** allowing participants to manipulate the audiovisual system rather than remain passive recipients.
- **Accessibility as a design method:** considering access requirements during the formation of an experience, not only after its completion.

This is an exploratory research prototype, not a medical device or a validated assistive technology. Deaf and hard-of-hearing communities are diverse, and the project does not claim to represent a universal mode of non-auditory music perception. Further development should include co-design and structured evaluation with Deaf and hard-of-hearing participants.

### Try the Web Experience

Open the browser version here:

## **[Launch the interactive experience on itch.io](https://yousufuma.itch.io/dfmp)**

For the best experience:

1. Use a desktop or laptop computer with a current version of Chrome, Edge, or Firefox.
2. Use headphones or speakers if you also wish to hear the source audio.
3. Click inside the game window once so the browser can activate audio and receive keyboard input.
4. Hold `Space` to begin the audiovisual response, then experiment with `W`, `S`, `A`, and `D`.

The browser build requires WebGL and keyboard input. Arduino/serial input and physical vibration hardware are not supported in the web version.

### Controls

| Input | Audio operation | Visual/spatial consequence |
|---|---|---|
| Hold `Space` | Play and fade in the audio; release to fade out and pause | Activates the audio-reactive environment, movement, and light systems |
| `W` | Increase playback pitch/speed | Accelerates orbiting and related motion responses |
| `S` | Decrease playback pitch/speed | Slows orbiting and related motion responses |
| `A` | Apply a high-pass filter, reducing lower frequencies | Moves the system toward a sharper, tighter, more horizontally unstable visual state |
| `D` | Apply a low-pass filter, reducing higher frequencies | Moves the system toward a softer, broader, more vertically fluid visual state |

### Audiovisual Mapping

The project uses a fixed 16-band spectrum model, covering approximately 20 Hz–20 kHz. A shared spectrum provider distributes normalised audio values to independent visual systems.

```mermaid
flowchart LR
    A["Audio source / Browser Web Audio"] --> B["16-band spectrum analysis"]
    B --> C["Amplitude and frequency data"]
    D["Keyboard interaction"] --> E["Pitch and filter state"]
    C --> F["Creature movement"]
    C --> G["Procedural beams and light"]
    C --> H["Shader and material response"]
    E --> F
    E --> H
    I["Optional desktop hardware input"] -. "Not available in WebGL" .-> F
```

The mappings are deliberately relational rather than illustrative: the visuals do not simply display a conventional equaliser. Audio data affects the speed, radius, vertical movement, jitter, beam width, transparency, glow, and material behaviour of the scene, creating a spatial composition that changes with the sound.

### Key Features

- Real-time, cross-platform 16-band audio spectrum analysis.
- Browser-specific Web Audio integration for WebGL builds.
- Keyboard-controlled playback, pitch, high-pass filtering, and low-pass filtering.
- Procedural audio-reactive mesh and light beams.
- Sound-responsive creature movement using orbital motion and Perlin-noise variation.
- Shader-driven colour, displacement, vibration, and morphology changes.
- Optional serial input for experimental physical controllers in desktop builds.
- Modular scripts that allow different visual objects to respond to selected frequency bands.

### Technical Overview

- **Engine:** Unity `2022.3.60f1` (LTS)
- **Primary language:** C#
- **Browser target:** WebGL
- **Audio analysis:** 16 frequency bands with an approximately −70 dB noise floor
- **Web audio bridge:** custom WebGL JavaScript plugin using the browser's Web Audio analyser
- **Selected Unity packages:** Cinemachine, Animation Rigging, AI Navigation, Post Processing, TextMeshPro, Timeline, and Visual Scripting

On non-WebGL platforms, the spectrum provider can use the Unity audio pipeline and the project's audio-analysis dependencies. In WebGL, it switches to the included browser analyser bridge so the visual systems can continue to receive spectrum data.

### Repository Structure

```text
.
├── Assets/
│   ├── Scenes/
│   │   └── 1.unity
│   ├── Scripts/
│   │   ├── AudioSpectrumProvider.cs
│   │   ├── DJAudioPlayerii.cs
│   │   ├── MusicalFish.cs
│   │   ├── SmartBeamSystem.cs
│   │   ├── SnailEyeBeams.cs
│   │   ├── VisualModeController.cs
│   │   └── ...
│   ├── Shaders/
│   └── Plugins/WebGL/
│       └── WebAudioSpectrum.jslib
├── Packages/
└── ProjectSettings/
```

### Run the Project Locally

#### Requirements

- Unity Hub
- Unity Editor `2022.3.60f1`, or a compatible Unity 2022.3 LTS release
- Git and Git LFS if required by the repository assets

#### Installation

```bash
git clone https://github.com/yousufuma/Interactive-Design-for-Deaf-and-Hard-of-Hearing-Audiences.git
cd Interactive-Design-for-Deaf-and-Hard-of-Hearing-Audiences
```

Then:

1. Open Unity Hub and choose **Add project from disk**.
2. Select the cloned project directory.
3. Open `Assets/Scenes/1.unity`.
4. Enter Play Mode and use the controls listed above.

The first import may take several minutes. If Unity reports missing third-party packages or assets, review their original distribution terms and restore them through their authorised source.

### Create a WebGL Build

1. In Unity, open **File → Build Settings**.
2. Select **WebGL** and choose **Switch Platform**.
3. Add `Assets/Scenes/1.unity` to **Scenes in Build**.
4. Choose **Build** or **Build and Run**.
5. Serve the build through a web server; opening the generated HTML directly from the filesystem may prevent WebGL features from working correctly.

The custom browser spectrum plugin is located at `Assets/Plugins/WebGL/WebAudioSpectrum.jslib`. Browser audio normally requires a user gesture, so the experience should ask the participant to click the canvas before playback begins.

### Current Status and Limitations

This repository contains a research prototype developed during 2024–2025 and remains open to refinement.

- The browser version currently prioritises audiovisual interaction rather than tactile output.
- Keyboard interaction is designed primarily for desktop browsers.
- The present mappings demonstrate a design proposition; they do not establish that particular visual properties are universally equivalent to particular auditory experiences.
- Formal accessibility evaluation and participant studies are planned areas for future development.
- Performance may vary between browsers and devices because the work combines real-time audio analysis, shaders, lighting, and procedural animation.

### Future Development

- Co-design workshops with Deaf and hard-of-hearing participants.
- Comparative evaluation of different sound-to-image and sound-to-vibration mappings.
- Optional haptic and installation-scale outputs.
- User-adjustable sensitivity, contrast, motion, and visual-density settings.
- Reduced-motion and alternative interaction modes.
- Documentation of research methods, participant feedback, and design iterations.

### Citation

If you refer to this project in academic or creative work, you may cite it as:

> Ma, Hanran. *Interactive Design for Deaf and Hard-of-Hearing Audiences*. Unity-based interactive research prototype, 2024–2025. https://yousufuma.itch.io/dfmp

```bibtex
@misc{ma_interactive_design_dhh_2025,
  author       = {Ma, Hanran},
  title        = {Interactive Design for Deaf and Hard-of-Hearing Audiences},
  year         = {2025},
  howpublished = {Unity-based interactive research prototype},
  url          = {https://yousufuma.itch.io/dfmp}
}
```

### Author and Contact

**Hanran Ma (Yusuf Ma)**  
Interdisciplinary artist and creative technologist working across interactive media, sensory translation, and accessible experience design.

- Personal Website: [mahanran.com](https://mahanran.com/works)
- GitHub: [yousufuma](https://github.com/yousufuma)
- Email: [youcometwice@gmail.com](mailto:youcometwice@gmail.com)

### Rights and Third-Party Materials

Unless a separate `LICENSE` file states otherwise, the original project-specific code and documentation are provided for research viewing and educational reference; no blanket permission for redistribution or commercial reuse is granted.

This Unity project includes or references third-party packages, plugins, shaders, models, audio, and other assets. Those materials remain subject to their respective authors' licences and are not relicensed by this repository. Please check the licence and attribution files associated with each dependency before redistributing a build or reusing assets.

---

### 项目简介

**《面向聋人与听障观众的交互设计》**是一个基于 Unity 开发的研究型交互原型。项目探索声音如何通过运动、空间、光线、色彩和形态之间的关系被感知。它并不把无障碍视为作品完成后附加的一层功能，而是将其作为交互机制与视听构成的设计起点。

系统对音频进行实时分析，并将频率分布、振幅、音高和滤波状态等音乐参数映射到生物运动、程序化光束、着色器和环境元素之中。参与者可以主动改变声音，并观察这些变化如何重新组织视觉世界。

目前的浏览器版本主要呈现视听转译。实体振动、串口设备及其他触觉扩展属于该研究更广泛的发展方向，但不包含在 WebGL 在线体验中。

### 研究背景

本项目的核心问题是：

> 交互系统如何通过多重感官通道传达音乐的结构与情感，同时避免把声音设定为唯一具有权威性的体验形式？

项目围绕三个彼此关联的方向展开：

- **跨模态转译：**将声音参数映射为视觉和空间行为，而不是只用文字说明声音内容。
- **观众能动性：**让参与者可以操控视听系统，而不是仅仅被动接收作品。
- **作为设计方法的无障碍：**在体验形成之初考虑可及性，而不是在作品完成后补充无障碍功能。

这是一个探索性的研究原型，并非医疗设备或经过验证的辅助技术。聋人与听障社群内部具有多样性，本项目并不声称能够提供一种适用于所有人的非听觉音乐体验。未来的推进需要纳入聋人与听障参与者的共同设计和结构化评估。

### 在线体验

点击以下链接打开浏览器版本：

## **[在 itch.io 启动在线交互体验](https://yousufuma.itch.io/dfmp)**

为了获得更稳定的体验，建议：

1. 使用电脑端最新版 Chrome、Edge 或 Firefox 浏览器。
2. 如果希望同时听到原始音频，请使用耳机或扬声器。
3. 进入页面后先点击一次游戏画面，使浏览器允许音频播放并接收键盘输入。
4. 按住 `Space` 启动视听响应，然后尝试 `W`、`S`、`A`、`D`。

网页版本需要 WebGL 和键盘输入，不支持 Arduino、串口输入或实体振动硬件。

### 操作方式

| 按键 | 声音操作 | 视觉／空间结果 |
|---|---|---|
| 按住 `Space` | 播放并淡入音频；松开后淡出并暂停 | 激活环境、生物运动和光线系统的音频响应 |
| `W` | 提高播放音高／速度 | 加快环绕运动及相关动态响应 |
| `S` | 降低播放音高／速度 | 减慢环绕运动及相关动态响应 |
| `A` | 启用高通滤波，削弱低频 | 使系统趋向更锐利、紧凑、具有水平不稳定感的视觉状态 |
| `D` | 启用低通滤波，削弱高频 | 使系统趋向更柔和、宽阔、具有垂直流动感的视觉状态 |

### 视听映射机制

项目采用固定的 16 频段频谱模型，覆盖约 20 Hz–20 kHz。统一的频谱分析组件会将归一化后的音频数据分发给多个相互独立的视觉系统。

这些映射强调的是关系，而不是对音乐进行图解式说明。视觉系统并非简单显示传统均衡器；音频数据会影响场景中的运动速度、环绕半径、垂直位移、抖动、光束宽度、透明度、辉光和材质行为，从而形成随声音持续变化的空间构图。

### 核心功能

- 跨平台实时 16 频段音频分析。
- 面向 WebGL 的浏览器 Web Audio 接入。
- 通过键盘控制播放、音高、高通滤波和低通滤波。
- 程序化生成的音频响应式网格与光束。
- 结合环绕运动和 Perlin 噪声变化的声音响应式生物运动。
- 由着色器驱动的色彩、位移、振动与形态变化。
- 在桌面版本中支持实验性实体控制器的可选串口输入。
- 模块化脚本结构，可让不同视觉对象分别响应指定频段。

### 技术概览

- **引擎：**Unity `2022.3.60f1`（LTS）
- **主要编程语言：**C#
- **网页目标平台：**WebGL
- **音频分析：**16 个频段，噪声阈值约为 −70 dB
- **网页音频桥接：**基于浏览器 Web Audio Analyser 的自定义 WebGL JavaScript 插件
- **部分 Unity 组件：**Cinemachine、Animation Rigging、AI Navigation、Post Processing、TextMeshPro、Timeline、Visual Scripting

在非 WebGL 平台中，频谱组件可以使用 Unity 音频管线及项目依赖的音频分析组件；在 WebGL 中，系统会切换到项目内置的浏览器分析桥接，使各视觉模块仍可持续接收频谱数据。

### 项目结构

```text
.
├── Assets/
│   ├── Scenes/1.unity                # 主要场景
│   ├── Scripts/                      # 音频、交互、运动与视觉控制脚本
│   ├── Shaders/                      # 音频响应式视觉材质
│   └── Plugins/WebGL/
│       └── WebAudioSpectrum.jslib    # 浏览器频谱分析桥接
├── Packages/                         # Unity 包配置
└── ProjectSettings/                  # Unity 项目设置
```

### 在本地运行

#### 环境要求

- Unity Hub
- Unity Editor `2022.3.60f1`，或兼容的 Unity 2022.3 LTS 版本
- Git；如果仓库中的资源使用 Git LFS，则还需要安装 Git LFS

#### 安装步骤

```bash
git clone https://github.com/yousufuma/Interactive-Design-for-Deaf-and-Hard-of-Hearing-Audiences.git
cd Interactive-Design-for-Deaf-and-Hard-of-Hearing-Audiences
```

然后：

1. 打开 Unity Hub，选择 **Add project from disk**。
2. 选择克隆后的项目目录。
3. 打开 `Assets/Scenes/1.unity`。
4. 进入 Play Mode，并使用前文列出的按键进行体验。

项目首次导入可能需要数分钟。如果 Unity 提示缺少第三方包或资源，请先核对其原始授权条款，再从合法来源恢复相关内容。

### 构建 WebGL 版本

1. 在 Unity 中打开 **File → Build Settings**。
2. 选择 **WebGL**，点击 **Switch Platform**。
3. 将 `Assets/Scenes/1.unity` 加入 **Scenes in Build**。
4. 选择 **Build** 或 **Build and Run**。
5. 通过网页服务器运行构建结果；直接从本地文件系统打开生成的 HTML，可能导致部分 WebGL 功能无法正常使用。

浏览器频谱插件位于 `Assets/Plugins/WebGL/WebAudioSpectrum.jslib`。由于浏览器通常要求用户主动操作后才能播放音频，体验页面应提示参与者先点击游戏画布。

### 当前状态与局限

本仓库包含一个开发于 2024–2025 年间、仍在继续完善的研究型原型。

- 当前网页版本优先呈现视听交互，而不是触觉输出。
- 键盘交互主要针对电脑端浏览器设计。
- 现有映射呈现的是一种设计命题，并不能证明某种视觉属性与某种听觉体验之间存在普遍等价关系。
- 正式的无障碍评估和参与者研究仍是后续工作。
- 由于项目同时使用实时音频分析、着色器、光照和程序化动画，不同浏览器与设备上的性能可能有所差异。

### 后续发展方向

- 与聋人及听障参与者开展共同设计工作坊。
- 比较和评估不同的声音—图像、声音—振动映射方案。
- 增加可选的触觉输出及装置规模的呈现方式。
- 提供可由用户调节的灵敏度、对比度、动态强度和视觉密度设置。
- 增加减少运动模式和替代性交互方式。
- 持续记录研究方法、参与者反馈与设计迭代过程。

### 引用方式

如需在学术或创作项目中引用本项目，可使用：

> Ma, Hanran. *Interactive Design for Deaf and Hard-of-Hearing Audiences*. Unity-based interactive research prototype, 2024–2025. https://yousufuma.itch.io/dfmp

BibTeX 格式见英文部分。

### 作者与联系方式

**Hanran Ma（Yusuf Ma／马瀚然）**  
跨学科艺术家与创意技术实践者，研究方向包括交互媒体、感官转译与无障碍体验设计。

- 个人网站：[mahanran.com](https://mahanran.com/works)
- GitHub：[yousufuma](https://github.com/yousufuma)
- 邮箱：[youcometwice@gmail.com](mailto:youcometwice@gmail.com)

### 权利说明与第三方材料

除非仓库中另有独立的 `LICENSE` 文件，本项目原创代码与文档仅供研究阅览和教育参考，并不默认授予重新分发或商业使用的完整许可。

本 Unity 项目包含或引用第三方软件包、插件、着色器、模型、音频及其他资源。这些内容仍受各自作者的许可协议约束，不因被包含在本仓库中而获得重新授权。在分发构建版本或复用资源前，请检查每项依赖所附的许可与署名要求。

---

If this project informs your research or practice, feedback and critical discussion are welcome.  
如果本项目对你的研究或创作有所启发，欢迎提出反馈并展开讨论。
