# 米粒 · MiliDesk

## 2.0 开发版

Windows 11 x64 桌面伙伴。首次启动可从六只原创像素伙伴中选择一只，或直接跳过。原有用户保留存档。右键桌宠，点第一行进入首页，在左侧进入伙伴、家园、今日、聊天、工坊和设置。

- **试试互动**　选择日常性格，拖动毛线球，或给伙伴设置一个不要进入的区域。宠物会逐渐形成偏好的活动时段和位置，可在设置里清除。
- **领养与家园**　不同角色各有一个领养名额。选择主宠后，最多邀请两位伙伴同屏。家园中的家具可直接拖动或点击。小屋里的动物跟随当前主宠。
- **创作**　工坊支持 96×96 动画、80×80 饰品和 192×116 家具。参考[制作教程](docs/WORKSHOP.md)。
- **情景陪伴**　聊天中确认一条记忆时可以选择回访日期。桌面只提示有新问候。云端对话、主动联网和共同记录发送分别控制。
- **下载**　[发行页](https://github.com/tamiahulbard-hue/cat_desktop/releases)与 main 的版本可能不同。检查版本号，或取对应 [Windows 构建](https://github.com/tamiahulbard-hue/cat_desktop/actions/workflows/windows.yml) 的 windows-x64 附件。

### 安装与升级

1. 先从托盘退出旧版，复制 `%LOCALAPPDATA%\MiliDesk` 作为备份。首次启动 1.6 及以上版本会先备份旧格式数据库。新版数据库不能直接交给 1.5 使用。
2. 便携版完整解压 `MiliDesk-win-x64.zip`，运行其中的 `MiliDesk.exe`。也可运行 `MiliDesk-Setup.exe` 安装到当前用户的 Programs 目录并创建开始菜单快捷方式。安装器依赖 Windows 自带的 .NET Framework 和快捷方式组件。程序未签名，使用 `Get-FileHash` 对照同名 .sha256 校验。
3. 登录启动默认关闭，用户可在设置启用当前 EXE。手动检查更新只访问 GitHub 发行列表，确认后打开下载页。切换版本前先在旧版本关闭登录启动。
4. 卸载时关闭登录启动，从托盘退出，移除对应版本目录与快捷方式。安装器不会覆盖同名旧文件夹。个人数据单独保留。需要删除数据时先在设置中确认清除。手动备份只含数据库，外观和密钥另存。

### 快速体验

一只会在窗沿走路、蜷在任务栏打盹的橘白像素猫。Windows 11 x64，简体中文，默认离线。[下载已发布版本](https://github.com/tamiahulbard-hue/cat_desktop/releases) · [各轮构建](https://github.com/tamiahulbard-hue/cat_desktop/actions)。main 分支可能包含更新的功能。

![米粒和雪团的动画演示](docs/companions.gif)

[查看米粒的全部动作](docs/poses.png) · 上图为两套角色的并排演示，可在伙伴家庭中邀请伙伴同屏。

[第二阶段开发任务书](docs/DEVELOPMENT-2.0.md) · [开发记录](docs/PROGRESS.md)

![黑糖、布丁、栗子和云朵](docs/family.png)

## 1.5 · 创意工坊

![雪团兔](docs/snowdrop.png)

右键选择创意工坊，可切换米粒和雪团兔，拖入本地 .milipack，预览动画、换装和家具。查看[制作规范与作品画廊](docs/WORKSHOP.md)。工坊里的检查更新按钮只在手动点击时访问 GitHub。设置顶部可切换 English / 简体中文，切换后重新打开面板。英文覆盖主要操作，部分提示、日记和对话仍使用中文。

## 1.4 · 对话与性格

支持 OpenAI Responses、[DeepSeek](https://api-docs.deepseek.com/)、[通义千问](https://help.aliyun.com/zh/model-studio/compatibility-of-openai-with-dashscope)、[智谱](https://docs.bigmodel.cn/cn/guide/develop/openai/introduction)、自定义 HTTPS Chat Completions 与 [Ollama](https://docs.ollama.com/api/chat)。自行启动 Ollama 并填写已安装的本地模型名。新云端模型需填写最新的每百万 token 美元价，模型可用性和额外费用以服务商为准。自选性格和八种安全表情。更换接收方时清空上下文，重新输入密钥。不同服务只保存最近一个云端密钥。

## 1.3 · 成长手账

打开小屋的「成长 · 日记与成就」。按本机日期记录相伴天数、专注分钟、有效摸头、爬窗与玩耍次数。不记录任务内容。好感度达 20、40、60、80、100 时关系升级，达到 80 后每天有一次礼物。关注节日彩蛋。离开不会扣好感。

## 1.2 · 米粒的小屋

![米粒的小屋](docs/home.png)

右键进入小屋，猫会随你回到面板，关闭面板即可回到桌面。小屋按昼夜和已选城市的降雨预报变换窗景。每日相伴获得一条小鱼干，专注完成获得两条。可换八件服饰或三套猫窝布置。生成源文件见 scripts/studio.py。

## 1.1 · 灵动陪伴

96×96 像素原画，共 82 组动作 653 帧（自 v1.6）。右键开启逗猫棒，移动鼠标引导米粒，右键收起。试试点尾巴、摸头、揉肚子。精力和好感度影响互动，快速连点会闹小脾气。切换到距离适合的普通前台窗口时可以跨窗跳跃。桌面活动会在全屏、锁定和专注时收敛。

## 开始使用

本地构建后取 artifacts/MiliDesk-win-x64.zip 和同名 .sha256 文件。用 PowerShell 的 Get-FileHash 核对 SHA256，解压整个包，双击 MiliDesk.exe。自带 .NET 10，保留同目录文件。未签名版本可能触发信誉提示，请核对来源，保持系统防护开启。无需注册，登录启动默认关闭。

- 轻点头部听呼噜，按住拖动，松开后会落到可用窗沿或任务栏。靠近空间足够的普通前台窗口侧边时有机会爬上去。
- 右键米粒可喂食、聊天、专注、设置作息、静音和大小。左键托盘图标会关闭穿透并找回米粒，右键托盘选择退出。关掉面板后猫还在。
- “今日”里添加待办，点任务下方的专注。计时结束时选择短休或新一轮，待办须手动完成。每四轮可以长休息。提醒可推迟或今天关闭。
- “今日”下方搜索并选择城市后才会自动更新预报。天气数据来自 [Open-Meteo](https://open-meteo.com/)，使用免费服务须符合[非商业使用条款](https://open-meteo.com/en/terms)。
- 未启用 API 时可摸头、喂食、保存偏好和接收本地问候。自由聊天需在设置里同意并配置服务，本机 Ollama 无需密钥。聊天正文默认只存内存，记忆需要单独确认。断开、删钥匙和撤回记忆可分别操作。

## 费用和隐私

API 与 ChatGPT Plus 独立计费。默认每日最多 20 次、每月估算上限 2 美元。联网测试和主动搭话共用额度。每次按最多 1500 输入、256 输出 token 预占，失败或没有用量时保留估算，实际金额请查服务商账单。标准每百万输入/输出 token 美元价按 2026-12-15 核对，[GPT-5.4 mini](https://developers.openai.com/api/docs/models/gpt-5.4-mini) 为 0.75 / 4.50，[GPT-5.4](https://developers.openai.com/api/docs/models/gpt-5.4) 为 2.50 / 15。部署前复核价格和可用性。

数据在 %LOCALAPPDATA%\MiliDesk，设置最下方可确认清除并退出。只需普通用户权限。程序使用窗口和屏幕几何、指针、空闲时长及锁屏状态。详见 [隐私](PRIVACY.md) 和 [安全](SECURITY.md)。

## 从源码构建

Windows 11 x64、PowerShell、.NET SDK 10.0.405，首次还原需要 NuGet。仓库已含 PNG、ICO、WAV 与清单，只在重绘时才需要 Python 3.13 和 Pillow 12.0.0。

```powershell
.\scripts\build.ps1
.\scripts\test.ps1
.\scripts\publish.ps1
.\artifacts\MiliDesk-win-x64\MiliDesk.exe
```

调试可运行 dotnet run --project src/MiliDesk.App，右键有动作预览和模拟场景。素材重建用 python scripts/art.py。测试结果在 artifacts/tests。发布脚本需要先完成锁定还原和构建。参阅 [进度与验证](docs/PROGRESS.md)、[手工测试](docs/MANUAL_TESTS.md)、[录制指南](docs/DEMO.md) 和 [贡献方式](CONTRIBUTING.md)。

## 常见问题

- 找不到猫时先退出全屏再点托盘，或再启动一次。睡眠时可右键唤醒。
- 预报为空时检查城市、网络和更新时间。断网仅显示同日缓存。
- 档案异常时先退出并复制整个数据目录，在副本中核对备份。恢复时把原目录改名，新建空目录并将选定的 .bak 副本命名为 mili.db。密钥仅能在原 Windows 用户环境解密。不要上传存档。
- 卸载时先退出，再移除程序目录。个人数据与程序分开存放。

## English

MiliDesk is an offline-first pixel cat for Windows 11 x64. Drag it onto window edges, pet it, or start a focus session from a task. Optional weather and user-funded OpenAI chat are off until configured. Extract the entire self-contained archive. The tray icon recalls the cat and disables click-through. See [English overview](README.en.md).

代码拟采用 MIT，原创视觉和音频单独见 [素材许可](assets/LICENSE.md)。第三方组件见 [声明](THIRD_PARTY_NOTICES.md)。公开前需确认权属、许可与发布仓库。

## v1.6.0 · 性格和连续动作

设置中选择日常性格，独立控制时段、摸头、摆放偏好的学习与清除。米粒新增追蝶、踩奶入睡、鼠标伏击、失足回望等动作，合计 82 组 653 帧。旧版工坊包继续使用原帧上限。

## v1.7.0 · 桌面游乐场

右键选择玩具与禁入区，可拖放六种道具，右键收起。毛线球有重力和反弹。分两次取鼠标位置框定一个禁入区，托盘可取消。

## v1.8.0 · 伙伴家庭

右键伙伴家庭，领养雪团、黑糖、布丁、栗子或云朵。选择一只主宠，可邀请两只伙伴同屏。左键摸伙伴，右键管理。每只独立保存名字、外观、日记、性格和记忆，首次使用旧档以最早日记日期作为纪念日。

## v1.9.0 · 自由家园

小屋中点击布置房间，可在六种房间摆放八件家具。关闭布置菜单后直接拖动，点按互动，右键收起。专注浇水、周年礼物与相伴 7、30、100 天纪念卡使用本地记录。

## v1.10.0 · 情景陪伴

聊天页记住这句时可选本地回访日期。设置中按主宠单独授权发送共同记录，默认关闭。新表情包括害羞、委屈、思考、安慰和困倦。

## v1.11.0 · 像素工作室

从创意工坊打开像素工作室。支持绘制、底稿换色、撤销、镜像、洋葱皮、逐帧预览、头区、饰品与家具。导出后用工坊选择并应用。

## v2.0.0 · 领养、七页控制面板与安装程序

从托盘右键菜单第一行进入首页。新档可命名或跳过领养，伙伴页可重看领养证。提供手动备份、可选登录启动、手动检查更新、当前用户安装器与便携版。

## v2.0.1 · 升级保护与性能基线

安装器与应用使用同一版本号。读取异常、只读存档时停止写入。优化伙伴窗口定位，修正启动位置。可在单独解压目录运行 `MiliDesk.exe --measure --pets=3 --seconds=7260 --cycles=50`，使用临时档，CSV 存在程序旁。

## v2.1.0 · 伙伴的自主生活

首页显示伙伴的打算、兴奋度、社交需求和疲劳。九种目标结合六种性格、时段和玩具，手动互动与专注可打断。在设置里可关闭学习或清除偏好。首次升级前自动备份 SQLite，回退请退出后用原版本备份恢复。

## v2.2.0 · 桌面四季

打开设置里的桌面四季，可选择按月份和已有天气缓存展示，或模拟春夏秋冬、下雨和雨后。仅显示一层可穿透的像素动画，默认关闭。支持低性能模式、节日日期覆盖与右键清场十分钟。不会为特效查询位置或天气。

## v2.3.0 · 独立领养与伙伴关系

在伙伴 → 领养与同屏中选择种类并输入名字，就能再领养一只同种伙伴。每个编号独立保存外观、记忆、成长。点击关系与共同经历里的任一对，可查五档熟悉度与最近互动。家庭保留最近 120 条互动。

## v2.4.0 · 像素小剧场与 GIF 合影

家园 → 小剧场可试演 30 个故事，双人剧需邀请另一只伙伴。自然演出每小时最多两次，同一剧目冷却 24 小时。右键、拖动或专注会打断。可导出 192 × 116、30 帧、6 秒 GIF，仅使用伙伴当前像素外观、内置道具和背景。
