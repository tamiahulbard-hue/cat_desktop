# 米粒 · MiliDesk 纯粹版

Windows 11 x64 上的原创离线像素伙伴。打开程序，米粒就出现在桌面。点击头部抚摸，按住拖动，松手落到任务栏或合适的前台窗口上沿。点右键喂食、更换宠物，或再邀请两位伙伴。

![米粒动作预览](docs/mili.gif)

[查看米粒逐帧动作](docs/motion.png)

![12 种伙伴的招牌动作与步态](docs/signatures.png)

## 安装与运行

- 先退出旧程序，复制整个 `%LOCALAPPDATA%\MiliDesk` 目录留存。新版使用独立的 pets.json，不会写回 v3.0 的 mili.db。还原旧版时退出新版并运行原程序。
- 便携 ZIP 请完整解压到新文件夹，双击 MiliDesk.exe。安装版 MiliDesk-Setup.exe 在当前用户 Programs 目录新建版本文件夹和开始菜单快捷方式。两种方式均为自包含程序，无需管理员权限。未签名，请核对来源和同名 .sha256。
- 左键托盘找回并取消穿透，右键可隐藏、显示或退出。再次启动同一桌面实例也能找回。卸载前关闭开机启动，退出后移除程序目录和对应快捷方式，存档独立保留。
- 右键设置可修改名字、性格、音量、大小、活动、攀爬、全屏隐藏、穿透与登录启动。第一份新档会从可识别的旧档导入伙伴。其他个体放在「休息中的伙伴」。
- 更换宠物会让原来的伙伴休息。邀请同种伙伴时可从「休息中的伙伴」按名字选择，保留各自的性格、熟悉度和进食间隔。原来的 v3.0 登录启动项如已开启，请在旧版先关闭。
- 单宠默认。12 种伙伴共享桌面采样，各自保存名字、性格与状态。最多三只同屏，同种可以重复。没有登录、联网、遥测或任务系统。

## 构建

使用 global.json 指定的 .NET 10 SDK，在仓库根依次运行 `./scripts/build.ps1`、`./scripts/test.ps1`、`./scripts/publish.ps1`。程序位于 artifacts/MiliDesk-win-x64，启动时保留其余文件。已包含内置动画，重绘时使用 Python 3.13 和 Pillow 12 运行 `python scripts/art.py`。

在可写的发布目录运行 `./MiliDesk.exe --measure --pets=1 --seconds=372`。三宠改用 `--pets=3`。测试静音且可穿透，会临时保持清醒，结束后自行退出。重复隐藏、换宠与重建使用 `--pets=2 --cycles=100 --seconds=85`。将 CSV 放到 artifacts/版本/perf 后运行 `python scripts/performance.py 版本`。完整验收须另做两小时连续观察。

在版本目录完成测试后，使用 `./scripts/publish.ps1 -Version 4.0.0` 和 `./scripts/verify-release.ps1 -Version 4.0.0` 打包、试解包及复验。请先用 `dotnet test MiliDesk.slnx -c Release --no-build --logger trx --results-directory artifacts/4.0.0/tests` 生成对应报告。验包需 Python 3 和当前 Windows 用户的可写目录。锁屏时只验证窗口标志、坐标和透明像素，实际鼠标命中另记为待测。

[第四阶段开发任务书](docs/DEVELOPMENT-4.0.md) · [迭代记录](docs/PROGRESS.md) · [隐私](PRIVACY.md) · [素材](assets/LICENSE.md) · [English](README.en.md) · [Windows 构建](https://github.com/tamiahulbard-hue/cat_desktop/actions/workflows/windows.yml)
