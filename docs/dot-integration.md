# 接入 Dot：把网页新回复同步到桌宠气泡

这是**可选、本机、实验性**的单向同步：在 Edge 打开并手动选中自己已有的 ChatGPT Dot 私聊，该页之后出现的助手文字和可读取的图片预览才会显示在豆龙气泡里；附件只显示文件名和「打开原消息」入口。聊天里你自己发的话不会转发；刷新、关闭页面或离开会话后停止。无网页浮窗；状态只在扩展菜单中。没有公用服务器，也不需要密码、Cookie、会话令牌或 API Key。

## 先区分三件事

| 功能 | 公开版说明 |
| --- | --- |
| Dot 可访问本机 | ChatGPT 自己的「电脑和应用」授权；与本项目的气泡同步或会话发送权限不同。 |
| Dot 网页回复 → 豆龙气泡 | 本文的实验功能。只镜像被选中会话的新助手文字、图片预览和附件入口；不发送网页消息。网页的三点气泡决定桌宠是否播放回应动画，不是模型内部思考。 |
| 豆龙输入框 → Dot 私聊 / 旅行自拍、手帐提醒、搭话、农场鱼塘回执 | 不在公开接入范围内；这套方法不会开放桌宠直发，也不会自动配置这些联动。公开仓库的本地游戏功能不依赖 Dot。 |

## 配置一次

1. 准备 Windows、Microsoft Edge、.NET 10 SDK，并用自己的账号登录 ChatGPT 网页。打开已有的 Dot 私聊，复制地址栏中的会话链接，不用另开会话。
2. 从仓库根目录构建桌宠和辅助程序：

   ~~~powershell
   dotnet build .\src\Doulong.Desktop.csproj -c Release
   dotnet build .\tools\WebBubbleSync\Host\Host.csproj -c Release
   ~~~

3. 在 Edge 打开 `edge://extensions/`，打开「开发人员模式」，点「加载解压缩的扩展」，选择仓库中的 `tools\WebBubbleSync\edge`。复制该扩展卡片中的 ID。不要使用他人的扩展 ID。
4. 在自己的 Windows 用户下运行以下命令（无需管理员权限）。用自己的两个值替换示例；它们是公开页面地址和本机扩展 ID，不是登录凭证：

   ~~~powershell
   .\tools\WebBubbleSync\Register-EdgeHost.ps1 -ExtensionId '<Edge 扩展 ID>' -DotUrl 'https://chatgpt.com/dots/<你选中的会话 ID>'
   ~~~

   此步骤只将匹配信息存入本机用户目录，并注册当前 Windows 用户的专用 Edge Native Messaging 主机；不会修改系统级设置。更换目标会话或移动编译目录后重跑此步。
5. 退出并重新打开从本仓库构建的豆龙（不会自动重启）。在该 Edge 私聊页打开扩展图标，或按 **Alt + Shift + 9**，点击「开启当前页同步」。同一时间限一个标签页。用一句无敏感内容的话发起测试：自己发的话不应进入气泡，只等助手的新回复。网页三点气泡出现才播放回应动画，隐藏或消失就停止。

默认未开启。刷新或离开后，回到目标私聊再手动开；不导入历史、不重放旧气泡。如果收不到，确认该标签页地址与注册时相同、扩展仍启用、运行的是**从新源码构建**的桌宠。文字最多显示前 20,000 个 UTF-16 单元。每条最多预览一张网页已加载、浏览器允许读取的图片（最长边 540 像素），最多列出八个可识别附件；不自动下载。图片不可读取时可点「打开原消息」。无法识别发送者的内容不转发。网页结构变动可能导致漏发；识别不准时不会放宽规则。此方式不是 ChatGPT 官方 Dot 接入 API。

## 网页状态联动

只监听实际三点状态气泡的可见范围、出现与消失，不看图标种类，不靠聊天内容或计时来推断。断开连接时的本机超时只负责关闭动画，不会启动；不会叫醒睡着的豆龙。需要排查时可查看扩展菜单里的开始和结束送达状态。

## 关闭或卸载

临时停止用扩展菜单里的「关闭同步」，或直接关闭该标签页。彻底卸载时，先关闭同步并在 Edge 移除扩展，再运行：

~~~powershell
.\tools\WebBubbleSync\Register-EdgeHost.ps1 -Unregister
~~~

只移除这套公开示例的用户级配置和注册，不删除存档。已显示在桌宠中的气泡按桌宠自己的记录规则处理。

## 技术做法

- [activeTab](https://developer.chrome.com/docs/extensions/develop/concepts/activeTab) 只在用户点击后授权该标签页；没有永久网站权限，不读取聊天历史、其他标签、Cookie 或页面网络请求。
- 消息快照从开启时的最后一条之后开始。只识别新的独立消息，先明确排除外层 `message-row.self`，再核对结构和消息行布局，等渲染稳定才同步；缺标记、结构不符或仍在生成时不转发。
- [Edge Native Messaging](https://learn.microsoft.com/en-us/microsoft-edge/extensions/developer-guide/native-messaging) 在扩展和本机辅助进程间传递消息。辅助程序验证指定扩展来源、指定会话、消息大小、新鲜度和角色字段，然后经过只允许当前 Windows 用户的命名管道传给 WPF；按消息 ID 去重。消息通过这条本机路径走，不上报第三方。
- 通用源码在 [tools/WebBubbleSync](../tools/WebBubbleSync/)；桌宠接收入口见 [CommunityBrowserBubble.cs](../src/Doulong/CommunityBrowserBubble.cs)。仓库不含已配置的地址、配对凭证、私用中转、存档或编译产物。

离线验证命令：从仓库根目录运行 `node --test .\tools\WebBubbleSync\verify.cjs`。测试不访问实际会话。
