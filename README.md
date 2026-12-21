# Speak in Character 0.1.0 Beta

## English

A character speech mod for Casualties Unknown on Windows x64 with BepInEx 5. Together is optional. Close the game and merge the BepInEx folder from this archive into the game folder. Upgrading from Head Speech? Move the old HeadSpeech and HeadSpeechSolo folders out of BepInEx/plugins first. Keep the existing configuration files.

The mod follows the game language for menus and previews. Speech rules follow the text you type. English rules cover greetings, survival needs, injuries, directions, team coordination, trading and some idioms. Unfamiliar wording may pass through unchanged. Check the preview before sending, especially near the 150-character limit. The mod does not translate messages.

### Solo or Together disabled

Press / while controlling your character. Press Enter to speak or Esc to cancel. The limit is 150 characters. Switching away from the game clears the draft. Under Settings → Game, toggle **Speak in character**. The preview shows the line passed to the game. Injuries and other conditions can change or prevent speech.

### Together enabled

Use the regular chat box. Under Settings → Game, **Send messages in character** changes what other players receive. **Show chat history in character** only changes how messages look on your screen. Both default to off. Commands and whisper targets are preserved. The server may still distort messages.

On hosts, KeepFragments defaults to on. It preserves recognized fragments when Together masks low brain health speech. To restore the original behavior, disable KeepFragments in BepInEx/config/local.cu.headspeech.cfg and restart.

## 中文

界面跟随游戏语言，角色改写跟随输入文字，不翻译消息。英文规则涵盖问候、求生需求、伤病、指路、组队、交易和部分习语。未识别的表达可能保留原文。接近 150 字符时会减少改写，发送前请看预览。

本版供单机和联机测试。反馈问题时请注明是否启用了 Together，并附上复现步骤。

适用于 Windows 64 位《Casualties Unknown》和 BepInEx 5。退出游戏，把压缩包里的 BepInEx 文件夹合并到游戏根目录。从旧版升级时，先把 BepInEx/plugins 下的 HeadSpeech 和 HeadSpeechSolo 文件夹移出插件目录。保留配置文件，首次使用单机模式会读取旧单机设置。统一配置路径为 BepInEx/config/local.cu.headspeech.cfg。

## 未安装或已禁用 Together

控制角色时按 / 打开输入框，Enter 说话，Esc 取消。输入中文时先确认候选词。原版「设置 → 游戏」底部可以开关「说话使用角色口吻」。最多 150 字，切出窗口清空草稿。预览为交给角色的台词，实际发声由原版控制，脑健康不高于 50 时可能无法说话。

## 已启用 Together

启动时自动使用 Together 聊天框，不再显示单机输入框。选项位于「设置 → 游戏」底部。

房主安装后，Host 下的 KeepFragments 默认开启。脑健康不高于 50 且清醒、未被清除记忆时，若 Together 把符合碎化格式的文字全部遮成下划线，房主会保留这些碎片。对房间内所有玩家生效，按文本格式识别。听觉失真仍可能改变结果。关闭该项并重启可恢复原行为。

原版「设置 → 游戏」底部的「发送使用角色口吻」独立切换发送模式，默认发原文，选择自动保存。开启后，角色改写的正文会随你按回车发送给原本的接收者，未安装扩展的队友也能收到。输入框下方显示发送预览，底部空间不足时改放侧边，侧边也放不下时隐藏预览。角色发送开启时暂时隐藏 Together 自带预览。启用 BodyEffects 时随心情、疼痛、创伤和脑健康更新，回车沿用同一草稿。预览是发送给服务器的内容，服务器可能再施加说话或听觉失真。发送前想保留原文可关闭该选项。

支持普通聊天、/team、/t、/whisper、/w。命令和私聊目标保留，其他斜杠命令、物品链接、转换后超过 150 字的消息以及没有可用角色时都发原文。配置文件的 Send.CharacterStyle 控制发送模式。角色发送独立于聊天记录显示。本地显示切换无法还原对方已经以角色口吻发出的文字。

「设置 → 游戏 → 聊天记录使用角色口吻」控制本机聊天框的显示，默认显示收到的原文。配置自动保存，头顶发言不受影响。不会修改发送内容、队聊范围和私聊范围。

切换也会影响当前记录里仍保留的玩家消息。角色口吻按接收时的人物状态生成。系统消息、含物品链接的行和缺少角色信息的行保留原样。服务器已施加的听觉或语言失真无法还原。

配置文件的 Chat.CharacterStyle 为 true 时使用角色口吻。

适用 Windows x64，BepInEx 5，Together 5.5.9。退出游戏后将 SpeakInCharacter 文件夹放到 BepInEx/plugins 下，更新时覆盖相同文件。移走该文件夹即可停用。无需启动输入法或模型。

本插件在本机收到玩家聊天后转换角色措辞。普通发言经 Together 的 Force 入口调用游戏 Talker.Talk，使用原版头顶文字、逐字显示、音效和发言限制。游戏可能因为意识、脑健康、心情或创伤而不发言，特定剧情也可能替换台词。服务器已有口部、水下、脑部失真时沿用联机模组的原生文字播放路径，避免二次失真。富文本物品链接由 Together 处理。

角色发送在聊天框提交前改写文字，随后使用 Together 原有的命令解析、校验和发送流程。其他客户端需要安装插件才能独立切换本地显示。已有明显沙丘口吻的输入会跳过措辞转换。各角色的措辞由本地规则生成。

在 BepInEx/config/local.cu.headspeech.cfg 修改后重启生效。

- Display.Enabled 关闭后沿用 Together 默认行为。旧版 TextSize 和 Distance 不再生效。
- Voice.Convert 控制三种角色的措辞转换。
- Voice.BodyEffects 控制状态处理。关闭时保留联机模组已经发送的状态效果。
- Voice.Actor0、Actor1、Actor2 分别控制口语、正式、沙丘。关闭某角色时保留 Together 默认行为。

运行日志出现 Attached native Talker speech 表示已接入。

## Build from source

Use Windows x64 with .NET Framework 4.x, PowerShell, Zig and a local copy of Casualties Unknown with BepInEx 5 and Together 5.5.9 installed. Together is needed to compile the optional adapter and run the integration checks. Players can use the same archive without Together.

~~~powershell
.\build.ps1 -GameRoot "C:\Games\Casualties Unknown" -Zig "zig"
~~~

The script runs voice, menu, chat and mode checks and builds the installation archive in dist. Keep the native core next to the plugin. The embedded adapter is loaded only when Together is present. The plugin identifier stays local.cu.headspeech for compatibility with older settings.

The checked-in native/voice.inc is ready to compile. To edit the Chinese dictionary, place jieba/dict.txt in native/freq-dict.txt and run python native/voice.py. See THIRD-PARTY-NOTICES.txt for the dictionary license. Game and mod dependencies are not redistributed here.

## License / 许可证

Speak in Character is released under the [MIT License](LICENSE). See [third-party notices](THIRD-PARTY-NOTICES.txt) for the jieba dictionary attribution and license.

本项目采用 [MIT 许可证](LICENSE) 发布。jieba 词典的版权和许可声明见[第三方声明](THIRD-PARTY-NOTICES.txt)。
