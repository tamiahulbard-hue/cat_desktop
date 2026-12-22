# 创意工坊 · Creator gallery

| 作品 | 内容 | 来源 |
|---|---|---|
| 米粒 Mili | 82 组基础动作和 72 组家具互动，内置目录加载 | scripts/sprites.py、habitat.py、studio.py |
| [雪团 Snowdrop](../assets/workshop/snowdrop.milipack) | 47 组兔子动作、花朵和草地 | scripts/workshop.py |
| 竹笋、海盐、芝麻、小刺、青豆、团栗 | 六种新伙伴，独立造型和步态 | scripts/animals.py |

![雪团](snowdrop.png)

[新增伙伴](newfriends.png) · [家具与表情](activities.png) · [社区工坊](COMMUNITY.md)

米粒的 1,661 帧仅用于内置目录。格式 1 作品包仍限制为 512 帧，缺少动作时会使用待机或对应的替代姿势。可在「专属伙伴」选猫或狗模板，手调或从本机照片框选取色，再保存作品、换外观或单独领养。

右键猫咪打开创意工坊。选择内置作品、选择本地文件或拖入一个 .milipack，动作下拉框可逐一预览。按“应用外观”确认。推荐性格需单独点击采用。换回米粒会移除当前外观副本。每个伙伴可以单独换外观。要建立独立存档，请在「伙伴家庭」中领养并选择主宠。佩戴自己的饰品或选择其他家具时，会优先使用自己的选择。选择“不佩戴”和“暖橘窝”可显示包内装饰。

## 制作方法

.milipack 是 ZIP。压缩时选中 pack.json 和所引用的 PNG 文件，不要套目录。可将内置包的副本改名为 .zip 解压查看。最小角色示例如下。

```json
{
  "format": 1,
  "name": "小伙伴",
  "greeting": "你好呀。",
  "personality": "治愈",
  "actions": {
    "idle": {
      "frames": ["one.png", "two.png"],
      "durationMs": [300, 360],
      "loop": true,
      "heads": [[26, 20, 56, 44], [26, 21, 56, 44]]
    }
  }
}
```

- 角色帧为 96×96。脚底中心 (48,88)。heads 可选，按每帧的左、上、宽、高定义头部。未填时复用米粒动作的坐标。动作 ID 取自 [清单](../assets/cats/mili/actions.json)。提供角色动作时必须含 idle，缺失动作回退 idle。
- 包可仅含性格、家具或饰品。personality 可从软萌、傲娇、高冷、活泼、治愈、学习搭子选择。greeting 是本地展示文字，不进入模型指令。furniture 可填写 192×116 的透明猫窝图文件名，accessory 可填写 80×80 饰品图文件名，按头部中心偏移 (-40,-31)。
- 素材限 8 位 RGBA PNG，只含 IHDR、IDAT 和 IEND。文件名使用字母、数字、下划线、连字符与 .png。单图最大 128 KiB，清单最大 256 KiB。每动作 1–48 帧，总帧数不超过 512，单帧时长 30–3000 毫秒。包及展开后总量各不超过 12 MiB。禁用嵌套目录和其他文件类型。
- 从可信作者获取素材，导入不会执行脚本、访问 URL 或解压到任意目录。应用前校验并解码，活动包复制到本地数据目录。
- 投稿可在 GitHub 提交 PR，附源文件、作品预览、授权说明和署名。仅上传有权再分发的原创作品。当前画廊由项目维护者审核并更新。

## English

Right-click the pet and open Workshop. Drop a local .milipack archive, inspect the animations and click Apply. The built-in Snowdrop pack is an editable example. Use a flat ZIP with pack.json and 8-bit RGBA PNGs without ancillary metadata. Sprite frames are 96×96, accessories 80×80 and furniture 192×116. Missing animations fall back to idle. Packs cannot supply scripts or service endpoints.

## 可视化编辑

右键宠物，选择创意工坊。先打开已有作品再点「打开像素工作室」，或先选择米粒建立空白作品。左键画、右键擦，选择猫咪底稿后可一键替换橘色。复制一帧并镜像或修改细节，输入每帧毫秒和头部范围，预览动画。使用 wear 制作饰品，bed 制作家具。每个角色动作最多 48 帧，总计 512 帧。空白图层不导出，角色至少包含 idle，每帧应有可见像素。导出到新文件后在工坊重新选择、预览并应用。关闭编辑器会放弃未导出的编辑。

行为字段 behavior 可选，数字 0 到 5 依次表示黏人、高冷、贪吃、胆小、调皮和慵懒。工坊需手动采用。编辑器重新编码图像并清除元数据，应用外观不会自动改写行为或记忆。
