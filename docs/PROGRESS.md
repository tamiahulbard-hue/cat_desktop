# 开发记录
2026-12-15 · Windows 11 22631 x64 / Windows PowerShell 5.1 / Python Pillow 12。
已读上级两份需求，根目录非 Git，cat_desktop 是无提交的 main，未发现 AGENTS.md。dotnet --info / --list-sdks 找不到命令，沙箱下载失败，改用工作区本地 SDK。
M0–M5 候选版已构建。本文记录首次提交前的本地验证结果，远端状态以 GitHub 为准。重开先查 git status、此文件末尾的验收表和 artifacts/TEST-REPORT.md。两份原始需求保留在仓库上级。

## M0
SDK 镜像超时，主站分段下载并核对 SHA512，安装在 ../.sdk，dotnet --info、--list-sdks 验证 10.0.405，运行时 10.0.16。PowerShell 复现环境如下。
```powershell
$env:DOTNET_ROOT=(Resolve-Path ..\.sdk).Path
$env:Path="$env:DOTNET_ROOT;$env:Path"
$env:DOTNET_CLI_HOME=(Resolve-Path ..\.local).Path
$env:NUGET_PACKAGES="$env:DOTNET_CLI_HOME\packages"
```
python scripts/art.py --prototype；dotnet restore MiliDesk.slnx；dotnet build MiliDesk.slnx -c Release --no-restore；dotnet test MiliDesk.slnx -c Release --no-build --logger trx --results-directory artifacts/tests。首次通过 4/4，NU1903 提示 SQLite 原生库 2.1.11 存在风险，改为显式锁定新版本再测。下文阶段沿用这组 build/test。

显式锁定 SQLitePCLRaw.lib.e_sqlite3 3.53.3 后还原成功，零警告零错误，4/4。MiliDesk.exe --smoke 退出码 0，WindowFromPoint 和前台检查 body/corner/focus/pass/recovered 均 True。T04 记事本手工待验证。进入 M1。

## M1
python scripts/art.py 生成运动、互动全套帧供状态机使用。Debug/Release 均零警告，测试 10/10。T01、T02、T03、T05、T06 模拟通过，覆盖十分钟负坐标、穿越、侧爬随动、拖动释放与拔屏、跟随、自娱和睡醒。实屏验证见手工表。下一步 M2。

## M2
生成并检查 18 组 PNG、4 个 WAV，新增三页签窗口、存档、养成与设置。12/12 通过，零警告。T07 SQLite 重开、72 小时、时钟倒退、喂食、夜间和冷却通过。临时档 --smoke 启动和三页签退出 0，body/corner/pass/recovered=True，但前后两次前台句柄不相同，focus=False，不能据此确认原因。T04 保持待验证，后续补验。下一步 M3。

## M3
修复 HttpClient 引用及 WrapPanel 类型。Release 0 警告，14/14 通过。T08/T09 模拟 SQLite、假时钟和假 HTTP，覆盖暂停重开、撤销、同时提醒、跨天缓存和空城市。实际 WPF --smoke 临时档自动创建待办、调用开始、将截止推进到过去、确认后进入休息，退出 0；read=True done=True break=休息 todoOpen=True。body/corner/sameFocus/inactive/pass/recovered 均 True。尚未手工点击全流程。下一步 M4。

## M4
Release 零警告，24/24。T10–T12 假 HTTP 与真实 DPAPI 往返、未授权零请求、记忆撤回后载荷、持久化预算、单飞、未知价、401/429/500、模拟超时、取消、迟到和缺用量通过。未请求付费服务。下一步 M5。


## M5 · 本地交付

- Windows PowerShell 5.1 初次直接执行 ps1 被默认执行策略阻止。仅在构建子进程使用 RemoteSigned，未修改系统策略。依次执行 powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\build.ps1、test.ps1 和 publish.ps1。build 执行 --locked-mode 还原及 Release 构建，test 执行 --no-build 并写 TRX。publish 使用 win-x64 --self-contained true --no-restore -p:PublishTrimmed=false。锁定还原 7 工程，0 编译警告，0 错误。测试工具提示 VSTEST_ARTIFACTS_DIRECTORY 回退临时目录，三个 TRX 均写入指定目录。
- 新增 T13 迁移失败测试，最终 25 通过、0 失败、0 跳过（Core 8、Infrastructure 15、Windows 2）。报告 artifacts/TEST-REPORT.md，原始文件见 artifacts/tests 中时间戳 22_32_22 的三份 TRX。
- 首次压缩使用 .NET Framework 默认反斜杠，与校验路径不同，脚本如期终止。改用显式正斜杠，补载 System.IO.Compression 程序集后重新打包通过。artifacts/MiliDesk-win-x64/MiliDesk.exe 与同级 ZIP、.zip.sha256 已生成。ZIP 75,226,071 字节，580 文件，SHA256 为 53B4557467FCA7A082AA5C6365D0E0F1198531B03223EC37BC77D24602C96400。
- 从 ZIP 解压到 artifacts/verify，在没有全局 dotnet 命令的本机运行两次 MiliDesk.exe --smoke。进程使用独立互斥量和临时档，2 秒后自动检查并退出。两个进程退出码均为 0，未发现残留。测试命令随后检查全局 dotnet，因未安装该命令返回 1，进程结果见 verify/MiliDesk-win-x64/smoke.log。未在干净虚拟机验证。
- 开源准备包括中英文说明、MIT 与独立素材许可候选稿、第三方声明和许可、贡献与安全指南、隐私、变更、BUG 模板、Windows CI、手测与演示指引。工作流仅本地准备，GitHub 托管执行待验证。无真实 API 调用和费用，未推送或发布。不要提交 artifacts、存档或测试机器信息。

### 验收状态

|编号|自动或模拟|实机、后续验证|
|---|---|---|
|T01|通过，固定种子 36000 步|实际十分钟待验证|
|T02|通过，横向插值、窄窗及上方过滤|实窗待验证|
|T03|通过，爬升、翻身、随动、移除|实窗移动与最大化待验证|
|T04|通过，最终包 WindowFromPoint、前台、穿透和找回|记事本连续输入和真实角落点击待验证。M2 曾观察前台变化|
|T05|通过，负坐标、模拟副屏、失去拖拽和拔屏|100%/150% 两屏、拔屏与任务栏自动隐藏待验证|
|T06|通过，动作、时段、交互与跟随模拟|手工触摸、作息和音量待验证|
|T07|通过，SQLite 与时间边界|真机休眠待验证|
|T08|通过，暂停、恢复、删除撤销、通知和去重|实际窗口自动执行加速流程通过，完整自然计时待验证|
|T09|通过，城市重名、缺数据、缓存过期和离线|实网待验证|
|T10|通过，未授权无请求、授权字段检查|系统网络监测待验证|
|T11|通过，记忆重开、删除、日限、DPAPI|完整面板操作待验证|
|T12|通过，假传输层与 SQLite 账本|真实 API 待授权验证|
|T13|通过，故障回滚与备份|本机解压、二次启动、菜单和退出通过，干净系统待验证|
|T14|通过，归档路径、文本密钥模式、许可、所有文件 CRC 与字节比对|手工断网与最终权属审核待验证|

### 续接事项

见 MANUAL_TESTS.md。静置 CPU、工作集、拖动观感、两小时 GDI/USER 句柄和内存趋势均待实测。当前版本未签名。部分数据按功能集合存入 SQLite 的 JSON 列，尚未细分为逐条关系记录。动画画面和 DPI 观感需要多机调校。记忆相关性使用类别、关键词及修改时间；常见凭证过滤不能保证识别所有敏感文本。发布前核对作者与权属、素材及代码许可、模型计价、仓库地址、版本、签名和发布许可。

## v1.1.0 · 灵动陪伴，96 像素动画、跨窗跳跃、好感互动与逗猫棒
Release 构建与 28 项 xUnit 测试通过。执行 scripts/publish.ps1 -Version 1.1.0 生成 win-x64 包，SHA256 已核对。远端构建结果见 Actions。
v1.1 远端 CI 通过。v1.2 自检改用当前帧头部，加入全屏隐藏开关。实测 initiallyFull=True、hiddenOnFull=True，允许显示后 visible/aligned/menu/room/read/done=True。全屏环境探测到上层窗口，body/recovered=False，普通桌面穿透与恢复仍待复验。

## v1.2.0 · 像素小屋、昼夜窗景、鱼干奖励与分层换装
Release 构建与 30 项 xUnit 测试通过。执行 scripts/publish.ps1 -Version 1.2.0 生成 win-x64 包，SHA256 已核对。远端构建结果见 Actions。

## v1.3.0 · 成长等级、六档关系、每日手账、足迹徽章与节日礼物
Release 构建与 33 项 xUnit 测试通过。执行 scripts/publish.ps1 -Version 1.3.0 生成 win-x64 包，SHA256 已核对。远端构建结果见 Actions。

## v1.4.0 · 可选模型服务、六种性格、日记润色与受限情绪动画
Release 构建与 39 项 xUnit 测试通过。执行 scripts/publish.ps1 -Version 1.4.0 生成 win-x64 包，SHA256 已核对。远端构建结果见 Actions。

### 后续迭代核对
v1.1–v1.4 已分别推送并通过 GitHub Actions。构建记录见 50508016312、50508972964、50509075408 和 50568197456。v1.5 从暂存文件导出干净源码，首次离线还原出现 NU1900，联网按锁文件重新还原后 0 警告、0 错误，49 项测试通过。英文面板、小屋、日记、看书、休息、雪团切换、工坊动画预览和恢复默认外观在临时档 WPF 自检通过。全屏覆盖下窗口命中复验仍未通过，详见 v1.1 后的记录。其他待验项见 MANUAL_TESTS.md。未调用真实模型服务。五轮迭代按 main 提交和 Actions 分别交付，未创建新 Release。

## v1.5.0 · 创意工坊、雪团兔、预览导入、英文操作界面和手动更新检查
Release 构建与 49 项 xUnit 测试通过。执行 scripts/publish.ps1 -Version 1.5.0 生成 win-x64 包，SHA256 已核对。远端构建结果见 Actions。

## v1.6.0 · 性格和连续动作

设置中选择日常性格，独立控制时段、摸头、摆放偏好的学习与清除。米粒新增追蝶、踩奶入睡、鼠标伏击、失足回望等动作，合计 82 组 653 帧。旧版工坊包继续使用原帧上限。

本机 Release 构建与全套测试 52 项通过。运行与恢复步骤见 [第二阶段任务书](DEVELOPMENT-2.0.md)。实体双屏、长期行为观察待验证。下一轮 1.7。

## v1.7.0 · 桌面游乐场

右键选择玩具与禁入区，可拖放六种道具，右键收起。毛线球有重力和反弹。分两次取鼠标位置框定一个禁入区，托盘可取消。

本机 Release 构建与全套测试 55 项通过。运行与恢复步骤见 [第二阶段任务书](DEVELOPMENT-2.0.md)。首次回归发现跨窗落空误播扒边，区分支撑失效和跳跃后复验通过。硬件多屏待测。下一轮 1.8。

## v1.8.0 · 伙伴家庭

右键伙伴家庭，领养雪团、黑糖、布丁、栗子或云朵。选择一只主宠，可邀请两只伙伴同屏。左键摸伙伴，右键管理。每只独立保存名字、外观、日记、性格和记忆，首次使用旧档以最早日记日期作为纪念日。

本机 Release 构建与全套测试 58 项通过。运行与恢复步骤见 [第二阶段任务书](DEVELOPMENT-2.0.md)。临时档窗口自检含双实例、穿透恢复、三宠显示、切换和工坊通过。已核对 1.6、1.7 远端 CI 通过。下一轮 1.9。

## v1.9.0 · 自由家园

小屋中点击布置房间，可在六种房间摆放八件家具。关闭布置菜单后直接拖动，点按互动，右键收起。专注浇水、周年礼物与相伴 7、30、100 天纪念卡使用本地记录。

本机 Release 构建与全套测试 60 项通过。运行与恢复步骤见 [第二阶段任务书](DEVELOPMENT-2.0.md)。验证余额、摆放边界、房间隔离、纪念日与重复奖励。下一轮 1.10。

## v1.10.0 · 情景陪伴

聊天页记住这句时可选本地回访日期。设置中按主宠单独授权发送共同记录，默认关闭。新表情包括害羞、委屈、思考、安慰和困倦。

本机 Release 构建与全套测试 62 项通过。运行与恢复步骤见 [第二阶段任务书](DEVELOPMENT-2.0.md)。模拟请求验证记录开关、回访取消和去重。未连接付费服务。下一轮 1.11。

## v1.11.0 · 像素工作室

从创意工坊打开像素工作室。支持绘制、底稿换色、撤销、镜像、洋葱皮、逐帧预览、头区、饰品与家具。导出后用工坊选择并应用。

本机 Release 构建与全套测试 63 项通过。运行与恢复步骤见 [第二阶段任务书](DEVELOPMENT-2.0.md)。已通过工作室两帧镜像导出、重读与窗口自检及整套雪团作品回环。下一轮 2.0。

## v2.0.0 · 领养、七页控制面板与安装程序

从托盘右键菜单第一行进入首页。新档可命名或跳过领养，伙伴页可重看领养证。提供手动备份、可选登录启动、手动检查更新、当前用户安装器与便携版。

本机 Release 构建与全套测试 68 项通过。运行与恢复步骤见 [第二阶段任务书](DEVELOPMENT-2.0.md)。已复验旧档升级、数据库备份、原始资源、角色关系及 WPF 隔离档全流程。NuGet 离线公告获取出现 NU1900，联机锁定还原后 0 警告。首次单宠预热后五分钟工作集均值 146.9 MiB、峰值 153.5 MiB，总句柄 1590 到 1669；之后改为加载即关流和 96 帧缓存。安装器试解包与 ZIP 逐文件一致。未测实体双屏、两小时、真实付费服务和干净系统安装，部分动态文本保留中文，未签名。1.6–1.11 六轮远端 CI 通过。后续先查最新 CI 和本地 artifacts/2.0.0/TEST-REPORT.md，再按 MANUAL_TESTS.md 复核。

## v2.0.1 · 升级保护与性能基线

安装器与应用使用同一版本号。读取异常、只读存档时停止写入。优化伙伴窗口定位，修正启动位置。可在单独解压目录运行 `MiliDesk.exe --measure --pets=3 --seconds=7260 --cycles=50`，使用临时档，CSV 存在程序旁。

Release 构建与测试 76 项通过。详见本机 artifacts/2.0.1/tests 和验包时生成的 TEST-REPORT.md。实体混合 DPI 双屏、干净系统安装和第三方服务仍待验证。按 [第三阶段指南](DEVELOPMENT-3.0.md) 接续。

S01–S04。v2.0.0 基线 68 项通过。单宠 60–360 秒 31 点，CPU 均值 0.043%，工作集均值 142.09 MiB、峰值 152.67 MiB，句柄 1491 → 1491，GDI 28 → 28，USER 23 → 25。三宠两小时采样中，已完成玩具窗口、编辑器数据和房间素材加载 50 轮，真实面板连续开关和多屏待测。接续 L01。

## v2.1.0 · 伙伴的自主生活

首页显示伙伴的打算、兴奋度、社交需求和疲劳。九种目标结合六种性格、时段和玩具，手动互动与专注可打断。在设置里可关闭学习或清除偏好。首次升级前自动备份 SQLite，回退请退出后用原版本备份恢复。

Release 构建与测试 82 项通过。详见本机 artifacts/2.1.0/tests 和验包时生成的 TEST-REPORT.md。实体混合 DPI 双屏、干净系统安装和第三方服务仍待验证。按 [第三阶段指南](DEVELOPMENT-3.0.md) 接续。

L01–L04。v2.0.1 的 Windows 工作流 51006758349 通过。固定种子模拟跨日、蝶舞中断与回窝，运行 216000 步引擎联动。修正觅食动作序列以嗅闻开场的测试预期。匿名轨迹由设置 MILI_TRACE 后运行 LifeTests 输出，见 artifacts/2.1.0/life-hour.csv.engine.csv。真实桌面一小时观察待验。接续 E01。

## v2.2.0 · 桌面四季

打开设置里的桌面四季，可选择按月份和已有天气缓存展示，或模拟春夏秋冬、下雨和雨后。仅显示一层可穿透的像素动画，默认关闭。支持低性能模式、节日日期覆盖与右键清场十分钟。不会为特效查询位置或天气。

Release 构建与测试 88 项通过。详见本机 artifacts/2.2.0/tests 和验包时生成的 TEST-REPORT.md。实体混合 DPI 双屏、干净系统安装和第三方服务仍待验证。按 [第三阶段指南](DEVELOPMENT-3.0.md) 接续。

E01–E03。v2.1.0 一小时引擎模拟有 200 次目标开始，涵盖六类。新绘 14 组环境图，见 [预览](seasons.png)。手动天气与季节模拟通过 WPF 临时档检查。自动场景依据降雨概率模拟，无法判断本地实时降雨。接续 F01。

## v2.3.0 · 独立领养与伙伴关系

在伙伴 → 领养与同屏中选择种类并输入名字，就能再领养一只同种伙伴。每个编号独立保存外观、记忆、成长。点击关系与共同经历里的任一对，可查五档熟悉度与最近互动。家庭保留最近 120 条互动。

Release 构建与测试 92 项通过。详见本机 artifacts/2.3.0/tests 和验包时生成的 TEST-REPORT.md。实体混合 DPI 双屏、干净系统安装和第三方服务仍待验证。按 [第三阶段指南](DEVELOPMENT-3.0.md) 接续。

F01–F03。存档版本 4 保留旧编号及旧分数映射，新增独立编号从 100 开始，关系用有序双 ID。测试旧档、重启、交换主宠、同类成长、两只非主宠、三宠竞争与取消。最多三只同时出现。接续 D01。

## v2.4.0 · 像素小剧场与 GIF 合影

家园 → 小剧场可试演 30 个故事，双人剧需邀请另一只伙伴。自然演出每小时最多两次，同一剧目冷却 24 小时。右键、拖动或专注会打断。可导出 192 × 116、30 帧、6 秒 GIF，仅使用伙伴当前像素外观、内置道具和背景。

Release 构建与测试 123 项通过。详见本机 artifacts/2.4.0/tests 和验包时生成的 TEST-REPORT.md。实体混合 DPI 双屏、干净系统安装和第三方服务仍待验证。按 [第三阶段指南](DEVELOPMENT-3.0.md) 接续。

D01–D04。v2.3.0 两次自检指针位置被遮挡，身体命中和找回待复核，本轮自检尝试其他点。逐剧回放、资源缺失、人数、取消与冷却均有回归。动画仍复用现有姿态，部分道具与走位为简化演绎，美术增量检查点尚未达到。接续 X01。
