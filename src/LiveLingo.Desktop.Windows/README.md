# LiveLingo.Desktop.Windows

Windows 桌面组合根，连接 App、Runtime 和 Platform.Windows。发布包含固定 Python worker、必要校验模块、CPU、ROCm 与 CUDA 12.8/13.0 profile 及各自的依赖锁，不包含模型权重。

控制窗提供实时翻译、历史记录、设置三个一级入口。主题默认跟随系统，也可选择浅色或深色；字幕使用独立深色背景。主题与字幕外观即时生效并串行自动保存，模型、语言、路径、保留期和快捷键停止后在设置页应用或撤销。未应用草稿不进入运行配置或自动保存，跨页面保留；数据目录切换只改变历史库位置，不迁移旧文件或设置文件。

开始会话时，DesktopSession 将已应用的识别语言、翻译目标语言和适用当前翻译来源及目标语言的词表固定到本场流水线。翻译来源为 API 时，标为仅供本地翻译的词表整份跳过。两种识别后端使用选定的源语言，两种翻译后端使用同一语言方向。DesktopHistory 将源语言和目标语言记录在会话摘要中。后续更改设置保留既有档案的语言记录。依赖安装快照省略用户自定义词库。

每次会话仅为所选本地阶段创建受 Job 监管的 ASR 或私有 Ollama；所选 API 阶段使用 HTTP 客户端。全 API 不要求本地推理环境或模型。DesktopSession 在完整流水线快照进入 UI 合并器前交给历史记录器；DesktopHistory 固定每场的数据目录，协调保存状态与启动、会话结束、每日的保留期清理。历史写在已应用的 `DataPath/history`，恢复采集仍属同一会话，前后采集代次分别保存。失败独立提示并保留可导出的内存快照，后续成功会话不会掩盖此前未恢复的失败；容量缺失明确显示部分保存，重试不能恢复已丢失内容。存储与版本规则见 [协议](../../docs/pipeline-protocol.md)。

关闭时先停止档案交互和实时 UI 消费，冲刷外观设置并停止会话，继续回收自有模型、音频和热键；不等待保存对话框关闭才开始模型清理。单场历史冲刷最多等待 10 秒，历史服务全部库和维护任务共享另一段 10 秒退出预算；超时记录失败，继续宿主与窗口清理。这不是整个应用退出耗时上限。外部目标和外部 Ollama 不受清理影响。

DesktopSession 为实时应用采集启用相邻短段续接，持续语音或衔接失败时从可信终点继续。直播待识别音频达到 600 秒仍按积压规则恢复，普通 WAV 回放沿用超限终止行为。主窗状态显示最近一次未识别范围的采集片段与起止秒数，涵盖短段重试失败及积压超限，历史记录器在同一会话登记缺口并保存各代次已识别的原译文。正常停止或正常完成仍按已结束归档，最终处理故障向历史传递中断原因。

运行中的快照触发自有进程巡检，两次巡检至少间隔一秒。停止时仍完整核对已登记进程的归属和退出结果。

OverlayBridge 负责 HWND、缩放与工作区位置。即时外观调整保留窗口位置，布局变化由视图模型合并保存。锁定时正文保持鼠标穿透，右上角小锁占用独立的 40×40 DIP 从属窗口。锁定且处于回看状态时，“回到最新”使用另一个 128×40 DIP 从属窗口。两个按钮窗口均按布局预留区的屏幕坐标定位，接受点击并保持前台应用的焦点。点击“回到最新”后，浮窗滚到最新有效识别句，隐藏返回按钮并保持锁定。解锁后可用正文滚轮回看、Ctrl+滚轮调字号、拖动窗口或调整边角尺寸。

新安装的设置默认位于 `%LOCALAPPDATA%\LiveLingoData\data\settings.json`；可用 `--settings <绝对JSON路径>` 指定独立配置。未指定路径且账户默认文件缺失时，依次从正在运行和当前账户登记的托管安装查找配置，位置规则见[用户指南](../../packaging/USER-GUIDE.md#首次准备依赖)。没有找到配置时，EXE 版调用与依赖安装工具共用的检测脚本，根据显卡和驱动预选本地识别环境。检测有超时，失败时选 CPU。升级继续读取已有设置和自定义路径。显式 `--verify <新目录> --settings <独立JSON路径> --seconds 20` 用于合成窗口检查，附加 `--wave <PCM16 WAV>` 或 `--target <PID>` 才启动真实模型。验证历史固定写到 `<验证目录>.data/history`，即使测试修改 DataPath 也不会切回用户历史；合成样稿只在验证入口建立。诊断结果不进入 Git。

验证模式使用 Avalonia 12 的 `PngBitmapEncoderOptions.Default` 保存 PNG，覆盖三个一级页面和设置分类的浅深主题、默认及最小尺寸，以及字幕锁定和解锁的组合渲染图。合成窗口可接收 `review-sample` 命令装入 40 条字幕。`subtitle-controls.json` 核对独立按钮的 HWND 样式、与布局预留区的对齐、随浮窗显隐和锁定时执行返回命令后的状态。原生脚本使用独立的 `<OutputDirectory>.settings.json`，手动验证也应显式传入独立 `--settings` 路径。桌面上的跨进程鼠标穿透、实际拖动与多屏 DPI 仍需通过真实输入和显示器另行验收。

单 EXE 首次安装默认使用用户应用目录；仓库 Start-LiveLingo.ps1 优先读取卸载记录，再查当前账户的默认安装目录，从安装根的稳定启动器打开。旧 ZIP 使用 app/desktop，迁移并确认更新正常后可清理。发布按 win-x64 选择平台资产并排除PDB。源码构建不会更新已安装程序，设置与模型保留在程序目录外，托管安装 packages 中的当前完整包用于后续差分还原。完整操作参见 [使用指南](../../packaging/USER-GUIDE.md) 和 [打包、替换与回退](../../docs/packaging.md)。

DesktopEnvironment 提供有限输出、15秒超时且可取消的 Python/驱动初检，本地模型只检查清单身份及长度；真实加载仍由会话负责。DesktopUpdates 隔离 Velopack，固定 GitHub 稳定源，元数据最多4 MiB、单请求30秒，更新包最多1 GiB、下载30分钟。Program 在创建宿主前禁用启动自动应用；用户请求安装后，DesktopApplication 先取消维护任务、结束既有退出流程，成功才调用等待退出的更新器，并保留原始启动参数。Velopack 使用 app/LiveLingo/current 与 packages；模型、设置和历史位于外部。

DesktopUpdates 使用固定 updates-win-x64 Release 的 SimpleWebSource，检查清单和 full/delta 下载均在同一固定地址，不经过 GitHub API、latest 别名或其他备用源；错误如实传播。多版本增量链由专用清单提供，缺少链时由 Velopack 回退完整包。

DesktopEnvironment.Setup 从已配置路径、固定本地资源目录、PATH、VIRTUAL_ENV 和 OLLAMA_MODELS 有界查找缺失路径，不递归扫描整盘，不替换已有不兼容资产。界面点击缺项后，通过 ArgumentList 执行包内 PowerShell，使用已应用设置的临时快照；进程执行策略不修改全局配置。输出保留最后8Ki字符，安装限时2小时，取消与关闭回收自有进程树并删除快照；完成后重新发现与检查。QwenModel 与 TranslationModel 分别执行，避免安装单个模型时要求另一套运行环境。

TranslateGemma 初检与路径发现优先读取 `manifests-v2/ollama.com/library/translategemma/<tag>`，仅在该文件不存在时使用 `manifests/registry.ollama.ai/library/translategemma/<tag>`。旧目录可能只是附加原清单引用的兼容副本，不能用其摘要代替有效新清单。新清单存在但指纹错误时明确失败；仍验证固定 digest 和所有引用 blob 的长度，不改写用户模型目录。

007 模型来源独立选择：DesktopEnvironment 仅发现与检查所选本地组件；全 API 不探测 Python/NVIDIA，也不读取本地 profile。DesktopSession 只创建所选本地进程，API 接入沿用有界调度与退出取消。整体 JSON 模板随构建和发布输出；安装快照清除 API Key，准备脚本同样按来源跳过不需要的组件。

WindowsPackageIdentity 从当前进程的 Windows 包身份读取四段版本。MSIX 启动跳过 Velopack bootstrap，DesktopUpdates 不创建更新器或下载器，检查时提示使用 Windows／商店更新，下载和应用入口也拒绝跨渠道更新。MSIX 无设置文件时由 Program 注入双 API 默认值，已有设置及本地模式能力保留；其他安装渠道默认值不变。
