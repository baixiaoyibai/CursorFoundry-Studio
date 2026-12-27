# CursorFoundry · 从一张参考图制作 Windows 指针

这是 Windows 制作端，不是桌面常驻软件，也不是模型训练工具。制作者需要模型服务和编译器，源码运行另需 Python；使用者拿到的成品只有 `安装鼠标主题.exe` 与 `卸载鼠标主题.exe`。程序仅处理当前用户，不切换整个 Windows 桌面主题。

## 直接使用

1. 源码用户请先按下文准备环境，再双击 `Studio.cmd`。使用 [GitHub Releases](https://github.com/baixiaoyibai/CursorFoundry-Studio/releases) 提供的 Windows x64 便携包时，完整解压后双击 **CursorFoundry.exe**。
2. 默认选 Codex，已用 ChatGPT 登录时模型名可留空。也可以选兼容图生图接口。制作模式三个选项直接可见，每次开始前任选一项：全动态（17 动态）、部分动态（后台工作、忙碌动态，其余 15 个静态）、全静态（17 静态）。首次默认部分动态，以后记住上次开始制作时选的模式。切换选项只更新数量与请求预估，不会直接调用模型。
3. 选单张有权处理的 PNG、JPG、WebP 或 BMP，点「开始制作」。图像会发送到选定的模型服务。生成后自动切图、去底、定位、合成、编码、模拟安装和卸载、校验、打包；不需要手工搬图或逐步批准。
4. 完成后「预览成品」可在浏览器本地试用；「打开成品文件夹」定位到 `%LOCALAPPDATA%\CursorFoundry\Studio\jobs\<本次任务>\release`。只分发该文件夹内的两个 EXE，或 release 目录旁的 `CursorFoundry.zip`。不要发送整个 jobs 目录。

## 模型与隐私

- **Codex**：需支持 `exec --json --ephemeral --ignore-user-config` 和内置图片生成的官方 CLI，先在本机用 ChatGPT 登录。使用订阅额度，不转计费 API，不改全局配置。模型名是 Codex 主模型，不是图片工具的模型名；实际图片模型由工具选择。检查真实生成完成事件、线程目录和新 PNG，协议不匹配则停止。命令以只读沙箱运行。参见 [Codex 图片生成](https://developers.openai.com/codex/image-generation)。
- **API**：仅支持 OpenAI 兼容的 `POST <Base URL>/images/edits`，multipart 文件字段 `image`、`model`、`prompt`、`n=1`，返回 `data[0].b64_json`。Base URL 需包含服务要求的版本前缀（例如 `https://api.openai.com/v1`）。不支持纯聊天/纯文生图或仅返回 URL 的接口。只用可信 HTTPS 地址或回环 HTTP，拒绝重定向。按所选服务计费，密钥用界面临时填写或设置 `CURSORFOUNDRY_KEY`，不要填到地址、配置文件或项目里。参见 [Images API](https://developers.openai.com/api/docs/guides/image-generation/)。
- 界面只记住生图方式、模式和是否重试。每次提交后清空密钥栏；仅官方默认 API 地址可从环境变量自动读取，自定义 API 地址需手填密钥并核对发送地址。CLI 使用 `CURSORFOUNDRY_KEY`，自定义地址还必须在命令中加 `--api-base https://你的服务地址/v1`，与配置中的完整地址匹配。不要加载来历不明的配置文件。
- 参考图按 EXIF 方向校正，最长边不超过 1536，移除元数据并清空全透明像素的颜色；画面本身不会打码。Codex 用临时目录存放净化后的输入，正常结束即清理，原始事件不写日志。服务商、代理、系统临时文件与 Codex 自身的记录不在工坊控制内。任务目录保留图集、缓存、帧和编译日志，仅供自己使用。需清理时先另存成品、关闭工坊，再删除不需要的任务及 cache。切勿把 active 或 history 当成缓存。
- 新版不再读取旧项目 jobs 目录。旧任务可能含私人图片及路径，保留本地，不要直接发布整个项目。

## 效率、失败及恢复

| 模式 | 原画分组（不重试） | 实际原画 | 原生输出 |
| --- | ---: | ---: | --- |
| static | 2 | 17 | 17 CUR |
| mixed | 3 | 23 | 15 CUR + 2 ANI |
| animated | 9 | 68 | 17 ANI |

- 一张图集容纳多个状态。每个动态状态由模型画 4 张关键帧，程序做透明度预乘的过渡，构成每循环 8 帧；不是 8 张独立 AI 原画。光标内含 32/48/64 三档。默认逐组串行，避免挤占前台和触发并发限制；本地抠图走 CPU，不加载显卡模型。
- 对参考图内容、服务、模型、提示词做摘要缓存；同一输出根目录同时只允许一个制作任务。重启后用原图及相同设置再点「开始制作」会复用有效图集，重新跑本地验收。坏图移到对应任务的 `rejected-*`。跨格、空白、裁切、完全重复等构图错误默认只重画该组一次，可关掉；登录、额度、超时、网络错误停止，不盲目再扣费。要全新一套而不复用缓存，命令行用不同的 `--output` 目录。
- `frames/hotspots.txt` 记录 32 像素基准点击位置。主流程强制 `-Strict`，任何状态缺帧、混入几何来源、热点异常或测试失败均不交付。自动检查能发现结构问题，不能保证模型没画反箭头、没有认错角色、点击手感完美。大面积荧光绿色主体可能和绿幕混淆。出货前建议看一遍 `tryout.html`，尤其手指、笔尖、方向和动画。
- `sources.json` 区分缓存和本次生成，`build.log` 记录编译和回滚测试，`native.json` 来自已编码文件的回读，`verified.json` 记录哈希和验收范围。`preview.gif` 与 `tryout.html` 都从成品 CUR/ANI 解码，不会写注册表。只认本次任务目录中的成品，不要拿根目录旧 `dist` 当作新版。

## 安装及卸载

普通安装确认后备份安装前指针、值类型及方案元数据到 `%LOCALAPPDATA%\CursorFoundry\active`，然后更换 17 个角色（Cross 映射至 Crosshair），不添加自启或服务。重复安装会停止。请保留配套卸载程序。换另一套前先卸载当前套。

**正常卸载会恢复 Windows 默认（Windows Aero），而不是装之前的自定义指针。** 只改变当前用户的光标方案，不重置鼠标速度等设置。卸载器带本主题标识和文件摘要，不再内嵌第二份主题。校验归属、备份和系统资源后再写入，成功后清理仍匹配的本主题资源，保留 `history-*` 备份。若发现当前指针已被其他软件改动、备份损坏或默认资源缺失，停止而不覆盖；出现普通写入或刷新失败会尝试逆序回滚。如果异常中断，请保留 active 和 history 目录，不要随手删除。旧版安装应配对旧版还原程序。

## 制作端准备及命令行

制作端目标为 Windows 10/11 x64，需自带 .NET Framework 4.x 的 csc.exe，自动流程直接调用系统编译器。订阅模式另需已登录的官方 Codex CLI。源码运行才需带 Tk 的 Python 3.11+；旧版 `make.ps1` 和相关开发者测试另需 PowerShell 7。`Studio.cmd` 优先使用 `.venv`。在项目目录执行：

```powershell
py -3 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
.\Studio.cmd
```

可用 CLI 从其他程序调用，`model.example.json` 是非密钥示例。做 API 版本请把副本中的 `provider` 改成 `api`，填好 `base` 和实际图生图 `model`。`attempts` 指构图质检的每组总尝试数（1–3）。

```powershell
.\.venv\Scripts\python.exe foundry.py .\参考图.png --mode mixed --config .\model.example.json
.\.venv\Scripts\python.exe -m unittest test_pipeline test_privacy -v
.\.venv\Scripts\python.exe studio.py --self-test
```

重新制作便携包：在干净的 Windows x64 虚拟环境安装 requirements.txt 和 PyInstaller，再执行 `python release_studio.py`。只收录指定的程序资源及依赖，解压到带空格与中文的路径后自动进行离线自测。`--self-test` 使用临时测试图，不调用真实模型，不安装主题。

## 本次测试范围

旧版用真实 Codex 订阅跑通过 mixed。隐私改版后仅使用原有缓存和离线测试素材进行构建，未复测新版联网生图。限制：未用第三方收费 API 真发图，未在隔离 Windows 桌面执行两个 GUI 的真实安装、注销、重登和卸载；Win32 只加载检查及模拟故障不代替实装。EXE 未签名。分发前请核对相关授权和签名要求。