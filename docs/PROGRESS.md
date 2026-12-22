# 纯粹版进度

从 [开发任务书](DEVELOPMENT-4.0.md) 和下方最近一轮接续。旧记录见 [v3.0 存档](https://github.com/tamiahulbard-hue/cat_desktop/blob/1b0a1f4/docs/PROGRESS.md)。2026-12-22 从干净的 main 1b0a1f4 开始，旧版 156 项包含已移除业务。记录的测试数仅对应当前版本，Windows 真机检查与自动化分开。构建日志和 TRX 位于本机 artifacts/版本/。版本提交及 Windows 任务按 git log 和 GitHub Actions 核对。

## v3.1.0 · 移除扩展功能，改用独立透明窗口

基线 1b0a1f4。移除七页主面板及网络、聊天、工具、家园、旅行、游戏、社区等模块。只加载 12 套内置动画，改为 WinForms 与分层窗口，保留基础运动、喂食、摸头和相遇。使用全新 pets.json。修复窗口测试退出前重复触发的问题。

Release 自动测试 22 项通过。双实例、透明角、穿透、喂食、存取、三宠和隐藏的窗口自检通过。旧版文件保留，下一轮补只读导入、音量与极简设置。
