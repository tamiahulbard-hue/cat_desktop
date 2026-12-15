# 贡献指南

使用 global.json 固定的 SDK。分支中保持单一变更，补充测试和变更记录。运行 scripts/build.ps1、scripts/test.ps1、scripts/publish.ps1，涉及交互时附 docs/MANUAL_TESTS.md 对应项与 Windows 缩放条件。测试应使用模拟时间和本地 HTTP 消息处理器。不得提交真实凭据、个人存档、机器日志或需要付费服务的测试。

Core 处理状态与接口，Windows 封装 Win32 和 DPAPI，Infrastructure 负责 SQLite 与网络，App 负责 WPF、托盘和调度。数据库使用版本化 SQLite 表，单例与集合按 JSON 存在 id/data 列中。迁移需保留备份。改动素材时同步提交 scripts/art.py 和生成结果，并说明来源和许可。公开提交前确认你有权许可相关改动。
