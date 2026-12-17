# 豆龙桌宠

Windows 本地桌宠。它可以沿任务栏移动，有方向动画和视线跟随，并支持本地互动。


## 画面预览

![豆龙桌宠的紫发小龙角色原画；开源基础版支持桌面移动、方向动画和本地互动](docs/images/doulong-desktop.jpg)

下图为**开发版美术预览**，不是实机截图；对应的地图、旅行与换装功能尚未全部合入当前公开版。

![从左到右：农场、鱼塘和旅行明信片的开发版美术](docs/images/doulong-world.jpg)

![豆龙穿着水手服、睡衣、邮差服、巫师服的角色原画](docs/images/doulong-outfits.jpg)

## 这个仓库是什么

这是可以从源码构建的基础版，不是当前完整测试 EXE 的可复现源码。测试 EXE 中的后续地图、旅行、服装等功能并未全部整合回这个源码快照。这里没有个人存档、聊天记录、专用中转、凭证或历史构建产物。

源码版禁用聊天服务和截图接入。默认不访问 Dot，不读取原安装的私用连接配置，也不需要 API Key。本源码版使用单独的本地数据目录，不覆盖安装版存档。

## 构建与测试

在 Windows 安装 .NET 10 SDK 后执行：

    dotnet build .\src\Doulong.Desktop.csproj -c Release
    dotnet run --project .\tests\Doulong.Tests.csproj -c Release -- .\src\Art

运行生成的 Doulong.exe 时保留同目录的运行文件和 Art 文件夹。

## 许可证

- 代码与软件说明：[MIT](LICENSE)。
- 豆龙自有美术：[CC BY 4.0](ART-LICENSE.md)。以清单所列的可授权素材为准。
- 第三方素材和依赖如有独立许可，以各自许可为准。