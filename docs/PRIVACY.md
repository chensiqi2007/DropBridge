# DropBridge 隱私權原則 (Privacy Policy)

**生效日期 / Effective Date**: 2026年11月27日  
**開發者 / 發行者 (Publisher)**: URL Time  
**應用程式名稱 (Application)**: DropBridge  

---

## 繁體中文版本 (Traditional Chinese)

URL Time（以下簡稱「我們」）非常重視您的個人隱私。本《隱私權原則》旨在向您說明 DropBridge 應用程式（以下簡稱「本軟體」）如何處理您的資料與裝置權限。

### 1. 核心隱私承諾：100% 本地點對點（P2P）傳輸
DropBridge 是一款專為 Windows 裝置與 Apple 裝置（iPhone、iPad、Mac 等）之間進行近場隔空投送（AirDrop）檔案傳輸設計的工具。  
**我們承諾：本軟體不設有任何雲端伺服器、中繼轉發伺服器、資料收集伺服器或第三方遙測追蹤服務。所有傳輸過程均為裝置間的本地直接連線。**

### 2. 資料收集與處理說明
* **傳輸檔案與內容**：
  您所選取發送的檔案，以及從其他裝置接收的檔案，均僅透過本地無線網路（AWDL / Wi-Fi 直連）直接在雙方裝置之間加密傳輸，絕不會上傳至任何雲端或伺服器。接收到的檔案只會儲存在您本機指定的接收資料夾中。
* **裝置探索與無線通訊**：
  * **藍牙（Bluetooth Low Energy）**：僅用於發送或接收近場 AirDrop 廣播信號，以便附近裝置能互相發現彼此，不收集亦不上傳任何藍牙識別資料。
  * **無線網路（AWDL / Wi-Fi）**：僅使用本地連結專用位址（Link-Local IPv6）建立點對點通訊，傳輸資料不經過外部網際網路。
* **聯絡人驗證資訊（選用）**：
  若您選擇啟用「僅限聯絡人」模式並匯入或設定電話號碼/電子郵件，該資訊僅在您的本機記憶體中轉換為不可逆的加密雜湊（SHA-256 前綴），用於離線與對端裝置進行身分比對驗證，絕不會傳送至任何外部伺服器。
* **本地設定與日誌**：
  您自訂的裝置名稱、接收路徑、通知喜好等設定，僅儲存在您本機的應用程式資料目錄中。本機除錯日誌（Logs）僅保存在您本機電腦內，供使用者自行排查問題或匯出，軟體絕不會自動上傳日誌。

### 3. 所需系統權限與用途
* **內部網路 / 網路通訊（Private Networks / Full Trust）**：用於在本地建立點對點通訊管道與 AirDrop 通訊協定連線。
* **檔案系統存取**：僅用於讀取您主動選擇投送的檔案，以及將接收的檔案儲存至本機目標資料夾。
* **藍牙連線**：用於近場喚醒與廣播探索信標。

### 4. 第三方共享與追蹤
* 本軟體**不包含**任何第三方廣告 SDK、分析統計套件或使用者行為追蹤代碼。
* 我們絕不會向任何第三方分享、販售、出租或透露您的任何個人資料或傳輸記錄。

### 5. 兒童隱私保護
本軟體為通用型傳輸工具，不會主動收集任何使用者的年齡或個人身分資訊，符合各項兒童線上隱私保護規範。

### 6. 隱私權原則之修訂
若本隱私權原則有任何重大變更，我們將在軟體更新日誌及版本說明中公告。

### 7. 聯絡我們
如果您對本隱私權原則或本軟體的資料處理方式有任何疑問，歡迎透過以下方式與我們聯繫：
* **開發團隊**：URL Time
* **官方網址 / 專案頁面**：https://apps.microsoft.com/detail/9P70X6FFXFFV
* **支援與諮詢**：請透過 Microsoft Store 應用程式支援頁面聯繫

---

## English Version

URL Time ("we", "us", or "our") is committed to protecting your privacy. This Privacy Policy explains how DropBridge (the "Application") handles your information and permissions.

### 1. Core Commitment: 100% Local Peer-to-Peer (P2P)
DropBridge is designed to facilitate local AirDrop-compatible file transfers between Windows PCs and Apple devices.  
**We do not operate any cloud servers, relay servers, telemetry services, or data tracking mechanisms. All file transfers occur entirely over direct, local peer-to-peer wireless connections.**

### 2. Information Handling
* **Transferred Files**: Files you choose to send or receive are transmitted directly between local devices over local wireless links (AWDL / direct Wi-Fi). No files or metadata are ever uploaded to the cloud or any intermediate server. Received files are saved exclusively in your chosen local download folder.
* **Device Discovery (Bluetooth & Wi-Fi)**:
  * **Bluetooth Low Energy (BLE)**: Used solely to broadcast or detect local discovery beacons for device pairing.
  * **Local Wireless (AWDL / Wi-Fi)**: Operates over link-local IPv6 addresses strictly between neighboring devices.
* **Contact Verification (Optional)**: If you enable "Contacts Only" mode, contact identifiers (phone/email) are processed locally into irreversible cryptographic hashes for offline handshake verification. They are never sent to external servers.
* **Local Settings and Diagnostics**: Custom settings and diagnostic logs remain exclusively on your local machine and are never transmitted automatically.

### 3. Permissions
* **Local Network**: Required for local peer-to-peer data transmission.
* **File Access**: Required only to read files you explicitly select for sending, and to write received files to your designated folder.
* **Bluetooth**: Required for local device proximity discovery.

### 4. Third-Party Sharing
DropBridge does not integrate any third-party analytics, tracking libraries, or advertising SDKs. We do not sell, share, or disclose user data to any third party.

### 5. Contact Us
For questions regarding this Privacy Policy, please contact URL Time via the Microsoft Store product support page:  
https://apps.microsoft.com/detail/9P70X6FFXFFV
