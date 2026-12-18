# 豆龙桌宠

Windows x64 单文件版：[GitHub Releases 下载](https://github.com/samokk-oss/doulong-desktop/releases/latest)。不用另外下载网页扩展；它随游戏解包，首次在 Edge 加载仍由玩家确认。

一个 Windows 桌面宠物。豆龙会在任务栏附近走动、张望、和你互动，也可以照看农场、去钓鱼、旅行和上班。

## 游戏预览

[在 B 站观看豆龙桌宠实机演示](https://www.bilibili.com/video/BV1wumdzhESB/)

![豆龙桌宠的角色美术](docs/images/doulong-desktop.jpg)

- **游戏地图**：从地图进入农场、鱼塘、旅行、商店和衣柜。
- **农场和鱼塘**：种植、收获和钓鱼，收获可以留在仓库，也能作为旅行补给。
- **旅行**：食物决定近、中、远路线，不扣金币。可以在出发后手动中止，也可以看本地旅行手帐和相册。公开版没有联网生成自拍。
- **换装**：水手服、睡衣、邮差服和巫师服。扭蛋抽服装碎片，攒齐同款 6 片后换整套；已解锁的服装可在衣柜穿戴。

![农场、鱼塘和旅行明信片美术预览](docs/images/doulong-world.jpg)

![水手服、睡衣、邮差服和巫师服美术预览](docs/images/doulong-outfits.jpg)

## 上班模式

从桌宠菜单选 **上班**，豆龙会在任务栏旁摆起小工位。**你敲键盘时，豆龙也会抬爪敲键；你移动或点击鼠标时，它也会跟着移动、按下鼠标。** 这些动作会响应你的实际键鼠操作，不是固定播放的动画。点 **下班** 后，按有效上班时长结算游戏金币。

![豆龙上班时的待机、左爪敲键和右爪敲键动作帧](docs/images/doulong-work.jpg)

## 桌面备忘录

在「聊天 → 备忘录」保存笔记后，有待显示的事项时，桌面会自动出现一块可拖动的手账面板。勾选完成的事项当天仍可看到，也可以取消勾选。等到本地日期进入第二天，仍勾选的事项才从桌面收起；原笔记不会删除。没有待显示的事项时，面板会自动隐藏。完成状态和面板位置只保存在本机。

## 接入 Dot 与气泡同步（可选）

一次配置本机订阅后，用 Edge 打开这条 Dot 私聊就会自动同步，无需点扩展或按快捷键。从此只把这段会话的新助手文字和可读取的图片预览送到桌宠气泡；附件可点击回原消息，网页三点状态气泡控制桌宠动画：**不转发你发的消息、不补历史、不在网页右下角弹提示。** 这不是桌宠输入框直发，也不会开放旅行、提醒或农场等 Dot 联动。

[查看接入步骤、同步用法、原理和卸载说明](docs/dot-integration.md)

## 从源码运行

需要 Windows 和 .NET 10 SDK。项目及其游戏模块从源码构建，不依赖已安装的豆龙或旧游戏 DLL。

    dotnet build .\src\Doulong.Desktop.csproj -c Release
    .\src\bin\Release\net10.0-windows\Doulong.exe

保留 EXE 同目录的文件及 Art 文件夹。运行综合自检（使用临时游戏状态）：

    .\src\bin\Release\net10.0-windows\Doulong.exe --check-community-integration
    dotnet run --project .\modules\EconomyTests\EconomyTests.csproj -c Release

命令行自检以进程退出码 0 表示通过。地图、旅行、衣柜和上班属于本地游戏功能；公开仓库不包含个人存档、Dot 配对、私人中转或屏幕采集。公开版的本地游戏数据独立存放，不覆盖原安装。

## 许可证

- 源码：[MIT](LICENSE)。
- 豆龙自有美术：[CC BY 4.0](ART-LICENSE.md)。
