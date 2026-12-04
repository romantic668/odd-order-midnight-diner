# 发布到 App Store:你要做的步骤

这个文件夹里已经备好:`listing.md`(商店文案、内购信息、审核备注)、`privacy-policy.md`(隐私政策草稿)、`privacy-labels.md`(隐私营养标签指南)、
`screenshots/`(5 张 1290x2796 截图)、`AppIcon_1024.png`(原创图标,已在项目里设为应用图标)。根目录的 `codemagic.yaml` 是云端打包配置。
**以下全是只有你本人能做的事**(要你的 Apple 账号、付款和签名),按顺序来:

## A. 账号与 App Store Connect(约 1–2 天,等 Apple 批准账号)
1. 注册 **Apple Developer Program**(99 美元/年),个人或公司都行。
2. https://appstoreconnect.apple.com > **协议、税务和银行业务**:填完"付费 App"协议、银行和税务,否则内购不能生效。
3. https://developer.apple.com/account > Identifiers > 新建 **App ID**,Bundle ID 填 `com.oddordergames.midnightdiner`
   (如果你想改成自己的域名,要同时改 Unity 的 Player Settings 和 `codemagic.yaml` 里的 `bundle_identifier`)。
4. App Store Connect > **我的 App > +** > 新 App:平台 iOS、名称、语言、Bundle ID、SKU,按 `listing.md` 填写。
5. **内购**:按 `listing.md` 的表创建两个"非消耗型"商品,ID 必须完全一致。
6. **App 隐私**:按 `privacy-labels.md` 填。**隐私政策网址**:把 `privacy-policy.md` 填好后放到任何公开网页(GitHub Pages 免费)。
7. 上传截图(`screenshots/`),粘贴文案和审核备注。年龄分级照实回答。
8. **AdMob**(https://admob.google.com):添加 iOS 应用,建一个"激励视频"广告单元。App ID 填进 Unity 的
   `Assets > Google Mobile Ads > Settings`,广告单元 ID 填进 `Assets/OddOrder/Resources/OddOrderAdsSettings.asset`,Mode 改成 **Live**。
   再建 GDPR 和美国各州的隐私消息。发布版如果 Mode 是 Live 但 ID 是空的、格式不对或还是 Google 示例 ID,构建会直接报错并停止。

## B. 打出 iOS 包(必须有 macOS,二选一)
**方案 1:Codemagic 云端(不用自己有 Mac)**
1. 注册 https://codemagic.io,连接放着这个项目的 Git 仓库(项目现在不是 git 仓库,要先 `git init` 并推到 GitHub/GitLab/Bitbucket;**不要把
   密钥或证书提交进去**,`.gitignore` 已经排除了 Library 等)。
2. Codemagic > Team settings > Integrations > **App Store Connect**:在 App Store Connect > 用户和访问 > 集成 > App Store Connect API 里创建
   API 密钥,上传到 Codemagic,名字填成 `codemagic.yaml` 里的 `odd-order-asc-key`(或改 yaml)。
3. Codemagic > Environment variables:建组 `apple`(变量 `APPLE_TEAM_ID` = 你的 10 位 Team ID)和组 `unity`(`UNITY_SERIAL`、
   `UNITY_USERNAME`、`UNITY_PASSWORD`)。**注意**:在云端激活 Unity 需要付费席位(Plus/Pro)的序列号;Unity 个人版需要走
   Codemagic 文档里的"手动激活文件"方式,我没有验证过。
4. 在 Codemagic 新建 iOS 代码签名(自动生成证书和描述文件),启动 `ios-testflight` 工作流。成功后会自动上传到 TestFlight。
   `codemagic.yaml` 是我按官方文档写的,**没有运行过**,第一次构建很可能需要小调整(例如 Unity 版本)。

**方案 2:有 Mac(自己的、借的)**
1. 装 Unity 6000.2.6f2 + iOS Build Support,打开项目,菜单 `Odd Order > Build Everything`(应用玩家设置和图标),在 Player Settings > iOS 填 Team ID。
2. File > Build Profiles > iOS > **Build** 导出 Xcode 工程;用 `Unity-iPhone.xcworkspace`(不是 xcodeproj)打开。
3. Signing & Capabilities:选你的 Team,确认有 **In-App Purchase**(没有就点 + Capability 添加)。
4. Product > Archive > Distribute App > App Store Connect > Upload。

## C. 测试与提审
1. App Store Connect > TestFlight:等构建处理完,自己先装一遍。
2. **沙盒测试账号**(用户和访问 > 沙盒):用它在 TestFlight 版里买两个班次,再测"恢复购买",并确认价格是真实的。
3. 在 TestFlight 版里测广告:AdMob 的 **测试模式**只用 Google 示例广告,正式上线前改 Live 后用你的测试设备 ID 再测。
4. 把构建关联到版本,为每个内购上传审核截图,点 **提交以供审核**。首次审核通常 1–3 天。

## 还没做过、我不能保证的事
- iOS 构建、内购(StoreKit)、广告、Xcode 工程都**没有在真机或 Mac 上跑过**。第一次一定先走 TestFlight。
- 内购商品必须在 App Store Connect 里处于"准备提交/已批准"状态,沙盒才买得到。