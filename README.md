# CursorFoundry Studio · Windows 指针工坊

用一张参考图生成一套 Windows 鼠标指针。选图、选模式、开始制作，工坊会请求模型绘制图集，再在本地抠图、对齐点击位置、合成动画和打包。生成工具本身不会安装主题。

**测试版 · Windows 10/11 x64**。在 Windows 11 上做了离线自测；未在独立 Windows 10/11 桌面实装验证。可执行文件未签名。

| 模式 | 静态 CUR | 动态 ANI | 首次生图组数（不含重试） |
| --- | ---: | ---: | ---: |
| 部分动态（默认） | 15 | 2 | 3 |
| 全静态 | 17 | 0 | 2 |
| 全动态 | 0 | 17 | 9 |

建议从部分动态开始：仅「后台工作」和「忙碌」会动。每个动态指针由 4 个关键帧插补成 8 帧。每个指针包括 32、48、64 像素三档。

## 下载便携版

[**下载 v0.1.0-beta.1 · Windows x64 ZIP**](https://github.com/baixiaoyibai/CursorFoundry-Studio/releases/download/v0.1.0-beta.1/CursorFoundry-Studio-v0.1.0-beta.1-Windows-x64.zip) · [发布说明和校验值](https://github.com/baixiaoyibai/CursorFoundry-Studio/releases/tag/v0.1.0-beta.1)

完整解压后双击 `CursorFoundry.exe`，请保留同目录的 `_internal`。无需另装 Python 或 PowerShell 7。需要配置下文任选一种生图服务。GitHub 自动提供的 **Source code** 是源码，不是便携版。

## 从源码启动

下载 **Code → Download ZIP**，完整解压。安装带 Tk 的 [Python 3.11 或更高版本](https://www.python.org/downloads/windows/)，在解压后的项目目录打开 PowerShell，执行：

```powershell
py -3 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
.\Studio.cmd
```

以后直接双击 `Studio.cmd`。程序使用 Windows 自带的 .NET Framework 4.x 编译器；制作主题不要求 PowerShell 7。

1. **选生图服务**。用已通过 ChatGPT 登录、支持内置生图的 [Codex CLI](https://developers.openai.com/codex/cli/)，或提供自己的兼容图生图 API。后者须支持 `POST /images/edits` 并返回 `b64_json`。不附送模型、密钥或额度。
2. **选模式和参考图**。只使用有权上传的素材。开始后图片会发给所选服务，可能产生费用。构图失败可自动重试，重试也可能计费。
3. **预览后再分享**。检查箭头、点击位置和动画。只分享 `CursorFoundry.zip`，里面有 `安装鼠标主题.exe` 和 `卸载鼠标主题.exe`。使用者无需配置模型。卸载恢复 Windows 默认指针，不是安装前的自定义方案。请保留配套卸载器。

## 隐私和反馈

- 密钥不要放进 JSON、源码、命令行参数或 Issue。界面不保存密钥、接口地址和模型名。清除图片元数据不等于遮挡画面中的敏感内容。
- `%LOCALAPPDATA%\CursorFoundry\Studio\jobs` 含私人图集、缓存和日志，**不要上传整个目录**。模型服务、代理、Codex 可能另有留存。
- 反馈问题请附 Windows 和 Python 版本、所选模式、脱敏错误信息，避免粘贴原始日志、用户路径和未授权图片。

## 开发与测试

详见[模型配置、故障处理和打包说明](AUTOMATION.md)。以下命令只做本地验证，不会安装主题或使用模型额度。完整单元测试中的旧构建脚本测试另需 PowerShell 7。

```powershell
.\.venv\Scripts\python.exe studio.py --self-test
.\.venv\Scripts\python.exe -m unittest test_pipeline test_privacy -v
```

`studio.py` 是窗口入口；`foundry.py` 处理图像和构建；`Forge.cs` 编码 CUR/ANI；`Engine.cs` 和 `App.cs` 实现当前用户的安装、卸载和错误回滚。`release_studio.py` 用于自行构建便携版。

## 许可

本项目采用 [MIT 许可证](LICENSE)，允许商用、修改及再发布，分发时须保留版权和许可声明。生成的安装器与卸载器已内嵌该声明。第三方依赖、参考图、模型服务和生成内容遵循各自的许可或条款。
