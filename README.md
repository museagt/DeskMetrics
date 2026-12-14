<div align="center">
  <img src="assets/icon.png" alt="DeskMetrics Icon" width="96" height="96" />
  <h1>DeskMetrics</h1>
  <p><strong>Windows 11 輕量級桌面系統資源浮動小工具</strong><br/>Lightweight Windows 11 Desktop System Resource Widget</p>
  <p>
    <a href="#繁體中文說明">繁體中文</a> •
    <a href="#english-documentation">English</a> •
    <a href="LICENSE">MIT License</a>
  </p>
</div>

---

## 繁體中文說明

**DeskMetrics** 是一款專為 Windows 11 設計的輕量級桌面系統資源即時監控 Widget（單一 `.NET Framework 4.8` 原生可執行檔，無需安裝額外執行期套件）。畫面與取樣邏輯對齊 Windows 資源監視器，支援**釘選置頂（不被遮蔽）**與**貼齊桌面（防 `Win+D` 縮小）**兩種層級模式。

### 主要特色
- **4 項可自選即時監控指標**（隨時可單獨勾選開關）：
  - **CPU**：`使用率 %`（對齊資源監視器 `% Processor Utility`）＋ `最大頻率 %`（`% of Maximum Frequency`）
  - **磁碟**：`磁碟 I/O`（自動縮放 `B/秒`、`KB/秒`、`MB/秒`）＋ `啟用時間 %`
  - **網路**：`網路 I/O`（自動縮放 `bps`、`Kbps`、`Mbps`，滑鼠懸停顯示下載 ↓／上傳 ↑）＋ `網路使用率 %`
  - **記憶體**：`硬性錯誤/秒`（Pages Input/sec）＋ `已使用實體記憶體 %`（含 `已用 / 總量 GB`）
- **雙檢視模式**：支援 **精簡數值模式**（直角緊湊卡片＋動態 4 段 LED 圖示）與 **示波器波形圖模式**（雙線即時曲線＋自動縮放上限標記）。
- **釘選最上層 / 貼齊桌面**：
  - 開啟「📌 釘選在最上層」時永遠浮於視窗前方（`HWND_TOPMOST`）。
  - 取消釘選時自動貼附桌面宿主層（`HWND_BOTTOM`）並攔截 `SC_MINIMIZE`，按下 `Win+D` 仍保持可見。
- **8 向自由拖曳縮放**：上、下、左、右四條邊框與四個角落皆可拖曳調整尺寸，圖表模式列高隨視窗高度等比例自動延展。
- **跟隨系統深淺色主題 & 透明度調整**：自動偵測 Windows 11 `AppsUseLightTheme` 切換深色／淺色外觀（亦可手動指定），並支援 `30%–100%` 不透明度調整、滑鼠穿透鎖定與開機自動啟動。

### 系統需求與編譯方式
- **作業系統**：Windows 10 / Windows 11（64 位元）
- **執行環境**：.NET Framework 4.8（Windows 10/11 內建）
- **從原始碼編譯**：
  ```bat
  Build.bat
  ```
  執行後將於專案根目錄產生 `DeskMetrics.exe`（使用 Windows 內建 `csc.exe`，免安裝 Visual Studio）。

---

## English Documentation

**DeskMetrics** is a lightweight, zero-dependency Windows 11 desktop system resource widget built with `.NET Framework 4.8` and WPF. Its metrics and visual style align closely with Windows Resource Monitor, featuring instant switching between **Always-on-Top (`HWND_TOPMOST`)** and **Desktop-Docked (`HWND_BOTTOM`)** modes.

### Key Features
- **4 Selectable Real-Time Metrics**:
  - **CPU**: Usage % (`% Processor Utility`, aligned with Windows Resource Monitor) + Max Frequency %
  - **Disk**: Disk I/O throughput (`B/s`, `KB/s`, `MB/s`) + Active Time %
  - **Network**: Network I/O (`bps`, `Kbps`, `Mbps`, with download/upload tooltip) + Utilization %
  - **Memory**: Hard Faults/sec (`Pages Input/sec`) + Physical Memory Used % & GB
- **Dual Display Modes**: Switch effortlessly between **Compact Numeric Mode** (clean 4-segment animated LED meter icons) and **Oscilloscope Graph Mode** (dual-line waveforms with auto-scaling ceilings).
- **Pin Always-on-Top or Dock to Desktop**:
  - **Pinned**: Stays visible above all application windows.
  - **Unpinned**: Docks cleanly to the desktop layer and resists `Win+D` minimize.
- **8-Way Edge & Corner Resizing**: Drag any edge or corner to resize smoothly; graph rows scale proportionally.
- **OS-Aware Light/Dark Theme & Customization**: Automatically follows Windows 11 Light/Dark system theme (or manual override), `30%–100%` opacity slider, optional click-through lock, and optional Start with Windows.

### Requirements & Build
- **OS**: Windows 10 / Windows 11 (x64)
- **Runtime**: .NET Framework 4.8 (pre-installed on Windows 10/11)
- **Build from Source**:
  ```bat
  Build.bat
  ```
  Compiles `DeskMetrics.exe` using the built-in .NET Framework `csc.exe` compiler.

---

## License

Released under the [MIT License](LICENSE).
